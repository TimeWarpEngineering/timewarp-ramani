#region Purpose
// Generator diagnostics and emission rules added by 060-008 (doActivity and fault transitions): a
// clean machine that compiles, one failing-input test per new rule (SM023 for a second Do, Else on a
// fault row and On<DoActivityFaulted>; SM012 for an async entry and a capturing Do; SM024; SM002 on a
// repeated fault type), the definition hash covering the new constructs, and the rule that a machine
// without a Do keeps its earlier emitted surface.
#endregion
#region Design
// Same shape as ramani-generator.phase4-diagnostics.cs: each input is Clean with one defect, in
// `public sealed partial class M`. Errors suppress emission; SM024 is a Warning, so its machine is
// still generated and must compile. Clean has a Do with a result behavior, an async Do on a second
// state, a fault row on a specific type beside an unguarded OnFault() (legal: not SM003), and
// completion transitions.
//
// MachineWithoutDo_Should_NotEmitThePump:
// A machine without a doActivity keeps its synchronous surface: no pump, no SendAsync.
//
// SecondDo_Should_ReportSM023:
// Figure 14.1 doActivity 0..1: a second Do is SM023 (Build throws).
//
// ElseOnAFaultRow_Should_ReportSM023:
// Ramani: the fallback of a fault row is a less specific type, so Else on one is SM023 (Build throws).
//
// OnDoActivityFaulted_Should_ReportSM023:
// Ramani: the pump's own records are not signals a transition takes (Build throws).
//
// AsyncEntryBehavior_Should_ReportSM012:
// Decision: only the doActivity may be async (14.2.3.9.1 runs entry inside the step).
//
// CapturingDoLambda_Should_ReportSM012:
// A Do lambda is copied into a static method, so it may not capture (the behavior rule).
//
// FaultRowWithoutADoActivity_Should_ReportSM024AndStillCompile:
// SM024: a fault row where no doActivity can fault. A Warning: the machine is still generated.
//
// TwoUnguardedFaultRowsOnOneType_Should_ReportSM002:
// SM002: two unguarded fault rows of one state on one exception type.
//
// DefinitionHash_Should_CoverTheDoActivityAndTheFaultType:
// The definition hash covers the doActivity and the fault type.
#endregion

using System.Text.RegularExpressions;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class DoActivityDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DoActivityDiagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Idle, Busy, Wait, Failed, End }
    public sealed record Go : ISignal;
    public sealed class Ctx { public int Count { get; set; } public Task<int> Work(CancellationToken ct) => Task.FromResult(Count); }

    public sealed partial class M
    {
      public static StateMachineDefinition Definition() =>
        {{chain}}
    }
    """;

  private const string Clean = """
    Machine.Named<S, Ctx>("m")
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .On<Go>().GoTo(S.Busy).Done())
          .State(S.Busy, b => b
            .Do<int>(static (ctx, ct) => ctx.Work(ct), static (ctx, result) => ctx.Count = result)
            .OnCompletion().GoTo(S.Wait).Done()
            .OnFault<TimeoutException>().GoTo(S.Idle).Done()
            .OnFault().GoTo(S.Failed).Done())
          .State(S.Wait, w => w
            .Do(static async (_, ct) => await Task.Delay(10, ct))
            .OnCompletion().GoTo(S.End).Done()
            .On<Go>().GoTo(S.End).Done())
          .Final(S.Failed)
          .Final(S.End)
          .Build();
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string With(string from, string to)
  {
    Clean.ShouldContain(from);
    return Clean.Replace(from, to, StringComparison.Ordinal);
  }

  private static string HashOf(string chain)
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    Match match = Regex.Match(text, "public const string DefinitionHash = \"([^\"]*)\";");
    match.Success.ShouldBeTrue();
    return match.Groups[1].Value;
  }

  public static async Task CleanDoMachine_Should_ReportNothingAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("private void StartBusyActivity()");
    text.ShouldContain("private static async global::System.Threading.Tasks.Task WaitDoActivity(");
    text.ShouldContain("public global::System.Threading.Tasks.Task<global::TimeWarp.Ramani.MachineStep> SendAsync(");
    text.ShouldContain("signal.Exception is global::System.TimeoutException");
    await Task.CompletedTask;
  }

  public static async Task MachineWithoutDo_Should_NotEmitThePump()
  {
    string chain = """
      Machine.Named<S, Ctx>("m")
            .Initial(S.Idle)
            .State(S.Idle, i => i.On<Go>().GoTo(S.End).Done())
            .Final(S.End)
            .Build();
      """;

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldNotContain("MachineMailbox");
    text.ShouldNotContain("SendAsync");
    await Task.CompletedTask;
  }

  public static async Task SecondDo_Should_ReportSM023()
  {
    string chain = With(".Do(static async (_, ct) => await Task.Delay(10, ct))", ".Do(static async (_, ct) => await Task.Delay(10, ct))\n.Do(static (_, _) => Task.CompletedTask)");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM023");
    Message(diagnostic).ShouldContain("state 'Wait' already has a doActivity");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ElseOnAFaultRow_Should_ReportSM023()
  {
    string chain = With(".OnFault().GoTo(S.Failed).Done()", ".OnFault().Else().GoTo(S.Failed).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM023");
    Message(diagnostic).ShouldContain("uses .Else()");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task OnDoActivityFaulted_Should_ReportSM023()
  {
    string chain = With(".OnFault().GoTo(S.Failed).Done()", ".On<DoActivityFaulted>().GoTo(S.Failed).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM023");
    Message(diagnostic).ShouldContain("Use .OnFault<TException>()");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task AsyncEntryBehavior_Should_ReportSM012()
  {
    string chain = With(".On<Go>().GoTo(S.Busy).Done())", ".Entry(static async ctx => await Task.Yield())\n.On<Go>().GoTo(S.Busy).Done())");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM012");
    Message(diagnostic).ShouldContain("only a doActivity (.Do(...)) may be async");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CapturingDoLambda_Should_ReportSM012()
  {
    string source = Machine(With(".Do(static async (_, ct) => await Task.Delay(10, ct))", ".Do(async (_, ct) => await Task.Delay(Pause, ct))"))
      .Replace("public sealed partial class M\n{", "public sealed partial class M\n{\n  private int Pause = 10;\n", StringComparison.Ordinal);
    source.ShouldContain("private int Pause = 10;");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldContain("SM012");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task FaultRowWithoutADoActivity_Should_ReportSM024AndStillCompile()
  {
    string chain = With(".On<Go>().GoTo(S.Busy).Done())", ".OnFault().GoTo(S.Failed).Done()\n.On<Go>().GoTo(S.Busy).Done())");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM024");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' has a .OnFault() transition");
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  public static async Task TwoUnguardedFaultRowsOnOneType_Should_ReportSM002()
  {
    string chain = With(".OnFault().GoTo(S.Failed).Done()", ".OnFault().GoTo(S.Failed).Done()\n.OnFault<Exception>().GoTo(S.Idle).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    ramaniGeneratorRun.SingleDiagnostic("SM002");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DefinitionHash_Should_CoverTheDoActivityAndTheFaultType()
  {
    string clean = HashOf(Clean);

    HashOf(With("static async (_, ct) => await Task.Delay(10, ct)", "static async (_, ct) => await Task.Delay(20, ct)")).ShouldNotBe(clean);
    HashOf(With("static (ctx, result) => ctx.Count = result", "static (ctx, result) => ctx.Count = result + 1")).ShouldNotBe(clean);
    HashOf(With(".OnFault<TimeoutException>()", ".OnFault<OperationCanceledException>()")).ShouldNotBe(clean);
    HashOf(Clean).ShouldBe(clean);
    await Task.CompletedTask;
  }
}
