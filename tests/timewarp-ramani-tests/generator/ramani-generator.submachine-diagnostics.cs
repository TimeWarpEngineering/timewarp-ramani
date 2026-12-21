#region Purpose
// Generator diagnostics and emission rules added by 060-009 (submachine states, entry and exit points).
// This file holds the shared fixtures and helpers, the clean pair of machines that compiles, three
// levels of nesting that compiles, and the definition hash covering the submachine. The partial files
// beside it hold the failing-input tests: .connection-points.cs (SM017, SM018, SM021, SM023, SM003,
// SM001) and .scope.cs (SM025 out-of-scope features, deep history over a submachine state included;
// SM022 on a containing machine whose submachine has an error).
#endregion
#region Design
// Each input is Clean with one defect: a child machine C (connection points in, out, alt) and a
// parent P holding it in a submachine state S.Hold. Errors suppress emission of the machine they are
// reported on; SM018 is a Warning, so its machines are still generated and must compile.
//
// ThreeLevels_Should_GenerateAndCompile:
// A submachine that holds a submachine (three levels), with an invariant on the top machine: every
// level generates and the result compiles, including host code that drives the top machine (Top.Run).
// The two-level behavior runs in uml-conformance/submachine.cs and the example traces.
//
// ChangingTheSubmachine_Should_ChangeTheContainingMachineHash:
// The containing machine's definition hash covers its submachine's definition.
//
// ChangingABinding_Should_ChangeTheHash:
// The definition hash covers the entry reference guard and the exit point bindings.
#endregion

using System.Text.RegularExpressions;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public partial class SubmachineDiagnostics_Given_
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

  private static Diagnostic Single(RamaniGeneratorRun ramaniGeneratorRun, string id)
  {
    ramaniGeneratorRun.Exception.ShouldBeNull();
    return ramaniGeneratorRun.GeneratorDiagnostics.Where(diagnostic => diagnostic.Id == id).ShouldHaveSingleItem();
  }

  private static string GeneratedFor(RamaniGeneratorRun ramaniGeneratorRun, string hint) =>
    ramaniGeneratorRun.GeneratedSources.Single(generatedSourceResult => generatedSourceResult.HintName == hint).SourceText.ToString();

  private static string ParentHash(string child, string parent)
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(child, parent));
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    Match match = Regex.Match(GeneratedFor(ramaniGeneratorRun, "Demo.P.Ramani.g.cs"), "public const string DefinitionHash = \"([^\"]*)\";");
    match.Success.ShouldBeTrue();
    return match.Groups[1].Value;
  }

  public static async Task Clean_Should_GenerateBothMachinesAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string child = GeneratedFor(ramaniGeneratorRun, "Demo.C.Ramani.g.cs");
    child.ShouldContain("public enum SubmachineResult");
    child.ShouldContain("ExitedVia_out,");
    child.ShouldContain("public SubmachineResult EnterVia_in(global::Demo.Ctx context)");
    child.ShouldContain("public SubmachineResult DispatchAsSubmachine(global::TimeWarp.Ramani.ISignal signal)");
    string parent = GeneratedFor(ramaniGeneratorRun, "Demo.P.Ramani.g.cs");
    parent.ShouldContain("private readonly global::Demo.C HoldSubmachine = new();");
    parent.ShouldContain("enabled0 ? HoldSubmachine.EnterVia_in(MachineContext) : HoldSubmachine.EnterDefault(MachineContext)");
    parent.ShouldContain("if (DispatchSubmachine(State, signal, out string? submachineRefusal))");
    await Task.CompletedTask;
  }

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
          string entered = top.MachineConfiguration.ToString();
          top.Send(new Finish());
          string left = top.MachineConfiguration.ToString();
          top.Send(new Go());
          return entered + " | " + left + " | " + top.MachineConfiguration;
        }
      }
      """;
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source(Child, Parent, Middle));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.HintName).ShouldBe(["Demo.C.Ramani.g.cs", "Demo.P.Ramani.g.cs", "Demo.Mid.Ramani.g.cs", "Demo.Top.Ramani.g.cs"]);
    GeneratedFor(ramaniGeneratorRun, "Demo.Mid.Ramani.g.cs").ShouldContain("public SubmachineResult EnterDefault(global::Demo.Ctx context)");
    await Task.CompletedTask;
  }

  public static async Task ChangingTheSubmachine_Should_ChangeTheContainingMachineHash()
  {
    string before = ParentHash(Child, Parent);
    string after = ParentHash(ChildWith(".On<Finish>().GoTo(CS.End).Done()", ".On<Finish>().GoTo(CS.End).Done().On<Alt>().GoTo(CS.One).Done()"), Parent);

    after.ShouldNotBe(before);
    await Task.CompletedTask;
  }

  public static async Task ChangingABinding_Should_ChangeTheHash()
  {
    string before = ParentHash(Child, Parent);

    ParentHash(Child, ParentWith("static ctx => ctx.Deep", "static ctx => !ctx.Deep")).ShouldNotBe(before);
    ParentHash(Child, ParentWith(".ViaExit(\"alt\", x => x.GoTo(S.End))", ".ViaExit(\"alt\", x => x.GoTo(S.Idle))")).ShouldNotBe(before);
    await Task.CompletedTask;
  }
}
