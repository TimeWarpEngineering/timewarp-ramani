#region Purpose
// Generator diagnostics and emission rules added by 060-009 (submachine states, entry and exit points):
// a clean pair of machines that compiles, one failing-input test per new rule (SM017 unknown entry
// point, unknown exit point and unknown machine type; SM018 unbound exit point; SM021 direct and
// indirect recursion; SM025 out-of-scope features, deep history over a submachine state included;
// SM023 for the Build rules; SM022 on a containing machine whose submachine has an error), the definition hash
// covering the submachine, and the rule that a machine without connection points or submachine states
// keeps its earlier emitted surface.
#endregion
#region Design
// Each input is Clean with one defect: a child machine C (connection points in, out, alt) and a
// parent P holding it in a submachine state S.Hold. Errors suppress emission of the machine they are
// reported on; SM018 is a Warning, so its machines are still generated and must compile.
#endregion

using System.Text.RegularExpressions;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class SubmachineDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<SubmachineDiagnostics_Given_>();

  private const string Child = """
    public sealed partial class C
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<CS, Ctx>("c")
          .EntryPoint("in", to: CS.Two)
          .ExitPoint("out")
          .ExitPoint("alt")
          .Initial(CS.One)
          .State(CS.One, o => o
            .On<Go>().GoTo(CS.Two).Done()
            .On<Alt>().ExitVia("alt").Done())
          .State(CS.Two, t => t
            .On<Go>().ExitVia("out").Done()
            .On<Finish>().GoTo(CS.End).Done())
          .Final(CS.End)
          .Build();
    }
    """;

  private const string Parent = """
    public sealed partial class P
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<S, Ctx>("p")
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .On<Go>().GoTo(S.Hold).Done())
          .Submachine<C>(S.Hold, h => h
            .ViaEntry("in", static ctx => ctx.Deep)
            .ViaExit("out", x => x.GoTo(S.Idle))
            .ViaExit("alt", x => x.GoTo(S.End))
            .OnCompletion().GoTo(S.End).Done())
          .Final(S.End)
          .Build();
    }
    """;

  private static string Source(string child, string parent, string extra = "") => $$"""
    using System;
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Idle, Hold, End }
    public enum CS { One, Two, End }
    public sealed record Go : ISignal;
    public sealed record Alt : ISignal;
    public sealed record Finish : ISignal;
    public sealed class Ctx { public bool Deep { get; set; } }
    public sealed class OtherCtx { }

    {{child}}

    {{parent}}

    {{extra}}
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string ParentWith(string from, string to)
  {
    Parent.ShouldContain(from);
    return Parent.Replace(from, to, StringComparison.Ordinal);
  }

  private static string ChildWith(string from, string to)
  {
    Child.ShouldContain(from);
    return Child.Replace(from, to, StringComparison.Ordinal);
  }

  private static Diagnostic Single(RamaniGeneratorRun run, string id)
  {
    run.Exception.ShouldBeNull();
    return run.GeneratorDiagnostics.Where(diagnostic => diagnostic.Id == id).ShouldHaveSingleItem();
  }

  private static string GeneratedFor(RamaniGeneratorRun run, string hint) =>
    run.GeneratedSources.Single(source => source.HintName == hint).SourceText.ToString();

  private static string ParentHash(string child, string parent)
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(child, parent));
    run.Exception.ShouldBeNull();
    run.Errors.ShouldBeEmpty();
    Match match = Regex.Match(GeneratedFor(run, "Demo.P.Ramani.g.cs"), "public const string DefinitionHash = \"([^\"]*)\";");
    match.Success.ShouldBeTrue();
    return match.Groups[1].Value;
  }

  public static async Task Clean_Should_GenerateBothMachinesAndCompile()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    string child = GeneratedFor(run, "Demo.C.Ramani.g.cs");
    child.ShouldContain("public enum SubmachineResult");
    child.ShouldContain("ExitedVia_out,");
    child.ShouldContain("public SubmachineResult EnterVia_in(global::Demo.Ctx context)");
    child.ShouldContain("public SubmachineResult DispatchAsSubmachine(global::TimeWarp.Ramani.ISignal signal)");
    string parent = GeneratedFor(run, "Demo.P.Ramani.g.cs");
    parent.ShouldContain("private readonly global::Demo.C HoldSubmachine = new();");
    parent.ShouldContain("enabled0 ? HoldSubmachine.EnterVia_in(MachineContext) : HoldSubmachine.EnterDefault(MachineContext)");
    parent.ShouldContain("if (DispatchSubmachine(State, signal))");
    await Task.CompletedTask;
  }

  // SM017: a ViaEntry naming an entry point the submachine does not declare.
  public static async Task UnknownEntryPoint_Should_ReportSM017()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaEntry(\"in\",", ".ViaEntry(\"inn\",")));

    Message(Single(run, "SM017")).ShouldContain("enters through 'inn', which is not an entry point of 'c' (its entry points: in)");
    run.GeneratedSources.Select(static source => source.HintName).ShouldBe(["Demo.C.Ramani.g.cs"]);
    await Task.CompletedTask;
  }

  // SM017: a ViaExit naming an exit point the submachine does not declare.
  public static async Task UnknownExitPoint_Should_ReportSM017()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", ".ViaExit(\"alt\", x => x.GoTo(S.End)).ViaExit(\"gone\", x => x.GoTo(S.End))")));

    Message(Single(run, "SM017")).ShouldContain("binds 'gone', which is not an exit point of 'c' (its exit points: out, alt)");
    await Task.CompletedTask;
  }

  // SM017: the submachine type has no machine chain in the compilation, so it declares no point.
  public static async Task SubmachineTypeWithoutAChain_Should_ReportSM017()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith("Submachine<C>", "Submachine<Plain>"), "public sealed class Plain { }"));

    Message(Single(run, "SM017")).ShouldContain("refers to 'global::Demo.Plain', which has no Ramani machine chain in this compilation");
    await Task.CompletedTask;
  }

  // SM018 (Warning): an exit point of the submachine with no ViaExit binding. Both machines still generate and compile.
  public static async Task UnboundExitPoint_Should_ReportSM018AndStillCompile()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", string.Empty)));

    Diagnostic diagnostic = Single(run, "SM018");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("submachine state 'Hold' has no .ViaExit(\"alt\", ...) for exit point 'alt' of 'c'");
    run.Errors.ShouldBeEmpty();
    GeneratedFor(run, "Demo.P.Ramani.g.cs").ShouldContain("which has no .ViaExit binding, so the transition has nowhere to go (SM018)");
    await Task.CompletedTask;
  }

  // SM021: a machine that is its own submachine.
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
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent, Self));

    Message(Single(run, "SM021")).ShouldContain("submachine state 'Hold' makes the machine its own submachine (r -> r)");
    run.GeneratedSources.Select(static source => source.HintName).ShouldNotContain("Demo.R.Ramani.g.cs");
    await Task.CompletedTask;
  }

  // SM021: A holds B, B holds A. Each machine on the cycle reports it.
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
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent, Pair));

    Diagnostic[] recursion = run.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM021").ToArray();
    recursion.Select(Message).ShouldBe
    ([
      "Machine 'a': submachine state 'Hold' makes the machine its own submachine (a -> b -> a); the active configuration would nest without end",
      "Machine 'b': submachine state 'Hold' makes the machine its own submachine (b -> a -> b); the active configuration would nest without end",
    ]);
    await Task.CompletedTask;
  }

  // SM025: deferral inside a machine used as a submachine is outside 060-009's scope.
  public static async Task DeferralInASubmachine_Should_ReportSM025()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".State(CS.Two, t => t", ".State(CS.Two, t => t.Defer<Alt>()"), Parent));

    Message(Single(run, "SM025")).ShouldContain("the machine is used as a submachine and defers signals");
    await Task.CompletedTask;
  }

  // SM025: a doActivity in a machine with a submachine state.
  public static async Task DoActivityBesideASubmachine_Should_ReportSM025()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".State(S.Idle, i => i", ".State(S.Idle, i => i.Do(static (_, _) => System.Threading.Tasks.Task.CompletedTask)")));

    Message(Single(run, "SM025")).ShouldContain("the machine has a submachine state and a doActivity");
    await Task.CompletedTask;
  }

  // Review round 1, M1: a submachine with an error is not generated, so its containing machine is not
  // emitted either. The containing machine gets SM022 naming the submachine, and the compilation has no
  // follow-on CS0426/CS1061 from generated code that calls the missing submachine protocol.
  public static async Task SubmachineWithAnError_Should_NotGenerateTheContainingMachine()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".On<Alt>().ExitVia(\"alt\").Done())", ".On<Alt>().ExitVia(\"alt\").Done()\n          .On<Go>().GoTo(CS.End).Done())"), Parent));

    Single(run, "SM002");
    Diagnostic notGenerated = Single(run, "SM022");
    notGenerated.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(notGenerated).ShouldContain("the submachine 'global::Demo.C' of state 'Hold' in machine 'p' has errors and is not generated");
    run.GeneratedSources.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // Review round 1, M1: the failure climbs every level. Top holds Mid, Mid holds the failing C.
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
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitPoint(\"alt\")", ".ExitPoint(\"alt\").ExitPoint(\"in\")"), Parent, Levels));

    Single(run, "SM023");
    run.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM022").Select(Message).Order(StringComparer.Ordinal).ShouldBe
    ([
      "No machine code is generated for this chain: the submachine 'global::Demo.C' of state 'Hold' in machine 'mid' has errors and is not generated; fix its diagnostics first",
      "No machine code is generated for this chain: the submachine 'global::Demo.C' of state 'Hold' in machine 'p' has errors and is not generated; fix its diagnostics first",
      "No machine code is generated for this chain: the submachine 'global::Demo.Mid' of state 'One' in machine 'top' has errors and is not generated; fix its diagnostics first",
    ]);
    run.GeneratedSources.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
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

  // Review round 1, M2 (UML 2.5.1 14.2.3.4.5 deep history, 14.2.3.4.7): deep history that can remember a
  // submachine state would enter the submachine again instead of restoring its configuration. SM025.
  public static async Task DeepHistoryOverASubmachineState_Should_ReportSM025()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent, HistoryHolder));

    Diagnostic diagnostic = Single(run, "SM025");
    Message(diagnostic).ShouldContain("the deep history of 'Box' can remember the submachine state 'Hold'");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
      .ShouldBe("History(HistoryKind.Deep, @default: HS.Hold)");
    run.GeneratedSources.Select(static source => source.HintName).ShouldNotContain("Demo.H.Ramani.g.cs");
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // Shallow history over a submachine state matches the spec (the remembered substate gets default
  // entry, which enters the submachine), so it generates and compiles.
  public static async Task ShallowHistoryOverASubmachineState_Should_GenerateAndCompile()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent, HistoryHolder.Replace("HistoryKind.Deep", "HistoryKind.Shallow", StringComparison.Ordinal)));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    GeneratedFor(run, "Demo.H.Ramani.g.cs").ShouldContain("private void EnterHistory_Box()");
    await Task.CompletedTask;
  }

  // SM023: the submachine runs over another context type (Build throws: it shares the context object).
  public static async Task SubmachineOverAnotherContext_Should_ReportSM023()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith("Machine.Named<CS, Ctx>", "Machine.Named<CS, OtherCtx>"), Parent));

    Message(Single(run, "SM023")).ShouldContain("runs over context global::Demo.OtherCtx, not global::Demo.Ctx");
    await Task.CompletedTask;
  }

  // SM023 (14.5.9.8 submachine_or_regions): a submachine state cannot declare a region.
  public static async Task RegionOnASubmachineState_Should_ReportSM023()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaEntry(\"in\", static ctx => ctx.Deep)", ".ViaEntry(\"in\", static ctx => ctx.Deep).Initial(S.Idle)")));

    Message(Single(run, "SM023")).ShouldContain("submachine state 'Hold' cannot declare an initial pseudostate (UML 2.5.1 14.5.9.8 submachine_or_regions)");
    await Task.CompletedTask;
  }

  // SM023 (14.5.9.8 submachine_states): a connection point reference on a state that is not a submachine state.
  public static async Task ViaEntryOnAPlainState_Should_ReportSM023()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".State(S.Idle, i => i", ".State(S.Idle, i => i.ViaEntry(\"in\")")));

    Message(Single(run, "SM023")).ShouldContain("state 'Idle' is not a submachine state; only submachine States can have connection point references");
    await Task.CompletedTask;
  }

  // SM023 (14.5.11.8 transition_vertices): ExitVia to an exit point the machine does not declare.
  public static async Task ExitViaAnUndeclaredExitPoint_Should_ReportSM023()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitVia(\"alt\")", ".ExitVia(\"other\")"), Parent));

    Message(Single(run, "SM023")).ShouldContain("targets exit point 'other', which is not a declared exit point");
    await Task.CompletedTask;
  }

  // SM023 (7.8.10): a connection point declared twice.
  public static async Task ConnectionPointDeclaredTwice_Should_ReportSM023()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".ExitPoint(\"alt\")", ".ExitPoint(\"alt\").ExitPoint(\"in\")"), Parent));

    Message(Single(run, "SM023")).ShouldContain("the connection point 'in' is declared twice");
    await Task.CompletedTask;
  }

  // SM003: two unguarded bindings of one exit point overlap.
  public static async Task TwoUnguardedBindingsOfOneExitPoint_Should_ReportSM003()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, ParentWith(".ViaExit(\"out\", x => x.GoTo(S.Idle))", ".ViaExit(\"out\", x => x.GoTo(S.Idle)).ViaExit(\"out\", x => x.When(static ctx => ctx.Deep).GoTo(S.End))")));

    Message(Single(run, "SM003")).ShouldContain("has an unguarded transition on exit point 'out'");
    await Task.CompletedTask;
  }

  // SM001: a state reached only through an entry point is reachable.
  public static async Task StateReachedOnlyThroughAnEntryPoint_Should_NotReportSM001()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(ChildWith(".On<Go>().GoTo(CS.Two).Done()", ".On<Finish>().GoTo(CS.End).Done()"), Parent));

    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // A submachine that holds a submachine (three levels), with an invariant on the top machine: every
  // level generates and the result compiles, including host code that drives the top machine (Top.Run).
  // The two-level behavior runs in uml-conformance/submachine.cs and the example traces.
  public static async Task ThreeLevels_Should_GenerateAndCompile()
  {
    const string Middle = """
      public sealed partial class Mid
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<S, Ctx>("mid")
            .ExitPoint("up")
            .Initial(S.Hold)
            .Submachine<C>(S.Hold, h => h
              .ViaExit("out", x => x.GoTo(S.Idle))
              .ViaExit("alt", x => x.GoTo(S.End))
              .On<Finish>().GoTo(S.Idle).Done())
            .State(S.Idle, i => i.On<Go>().ExitVia("up").Done())
            .Final(S.End)
            .Build();
      }

      public sealed partial class Top
      {
        public static StateMachineDefinition Definition() =>
          Machine.Named<CS, Ctx>("top")
            .Initial(CS.One)
            .Submachine<Mid>(CS.One, o => o.ViaExit("up", x => x.GoTo(CS.Two)))
            .State(CS.Two, t => t.Invariant(static ctx => !ctx.Deep, "shallow").On<Go>().GoTo(CS.End).Done())
            .Final(CS.End)
            .Build();

        public static string Run()
        {
          Top top = new();
          top.Start(new Ctx());
          string entered = top.Configuration.ToString();
          top.Send(new Finish());
          string left = top.Configuration.ToString();
          top.Send(new Go());
          return entered + " | " + left + " | " + top.Configuration;
        }
      }
      """;
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source(Child, Parent, Middle));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    run.GeneratedSources.Select(static source => source.HintName).ShouldBe(["Demo.C.Ramani.g.cs", "Demo.P.Ramani.g.cs", "Demo.Mid.Ramani.g.cs", "Demo.Top.Ramani.g.cs"]);
    GeneratedFor(run, "Demo.Mid.Ramani.g.cs").ShouldContain("public SubmachineResult EnterDefault(global::Demo.Ctx context)");
    await Task.CompletedTask;
  }

  // The containing machine's definition hash covers its submachine's definition.
  public static async Task ChangingTheSubmachine_Should_ChangeTheContainingMachineHash()
  {
    string before = ParentHash(Child, Parent);
    string after = ParentHash(ChildWith(".On<Finish>().GoTo(CS.End).Done()", ".On<Finish>().GoTo(CS.End).Done().On<Alt>().GoTo(CS.One).Done()"), Parent);

    after.ShouldNotBe(before);
    await Task.CompletedTask;
  }

  // The definition hash covers the entry reference guard and the exit point bindings.
  public static async Task ChangingABinding_Should_ChangeTheHash()
  {
    string before = ParentHash(Child, Parent);

    ParentHash(Child, ParentWith("static ctx => ctx.Deep", "static ctx => !ctx.Deep")).ShouldNotBe(before);
    ParentHash(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", ".ViaExit(\"alt\", x => x.GoTo(S.Idle))")).ShouldNotBe(before);
    await Task.CompletedTask;
  }
}
