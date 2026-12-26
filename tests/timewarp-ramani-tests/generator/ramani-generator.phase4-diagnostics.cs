#region Purpose
// Generator diagnostics added by 060-007 (deferral, state invariants and completion transitions): one
// failing-input test per diagnostic (SM014 in its forms, SM015 in both forms, SM016, SM019 in three
// forms, SM020 in two forms), the rules Build() enforces that SM023 now covers (a deferral twice, an
// invariant name twice, a violation transition that does not leave its state), the definition hash
// covering the new constructs, and a clean machine that uses all four features and compiles.
#endregion
#region Design
// Same shape as ramani-generator.hierarchy-diagnostics.cs: each input is the Clean machine with one
// defect, in `public sealed partial class M`. Errors suppress emission; SM016 is a Warning, so its
// machine is still generated and must compile.
// Clean uses: Defer<Back> in Idle with only a guarded transition on Back (a deferral that can take
// effect); an invariant with .OnViolation() in Busy; .OnCompletion() on a simple state (Settle) and
// on a composite with a Final substate (Group).
//
// DeferWithAnUnguardedTransitionOnTheSameType_Should_ReportSM014AndNotEmit:
// SM014, UML 2.5.1 14.2.3.4.4: an unguarded transition from the deferring state overrides the deferral.
//
// DeferWithAnElseTransitionOnTheSameType_Should_ReportSM014:
// An Else row that does not go into a junction is always enabled when its guarded siblings are false.
//
// DeferWithAnElseTransitionIntoAJunction_Should_ReportSM014:
// An Else row into a junction is always enabled as well: an emitted junction is exhaustive (SM006
// rejects one with no else and no constant-true branch), so its Select never fails (review M2).
//
// DeferWithAnUnguardedTransitionOnASupertype_Should_ReportSM014:
// 14.2.3.9.2: a signal of a compatible type matches the trigger, so an unguarded transition on a
// supertype of the deferred record also overrides the deferral.
//
// DeferWithOnlyGuardedTransitionsOnTheSameType_Should_NotReportSM014:
// Guarded rows only: the deferral is the fallback when every guard is false, which is legal.
//
// CompletionTransitionWithATrigger_Should_ReportSM015:
// SM015, UML 2.5.1 14.2.3.8.3: a completion transition has no trigger, so `.OnCompletion().On<T>()`
// does not bind and the interpreter names the rule.
//
// CompletionTransitionWithATwoParameterGuard_Should_ReportSM015:
// The other form: a guard that takes the signal (two parameters) on a completion transition.
//
// CompletionFromACompositeWithoutAFinalSubstate_Should_ReportSM016AndStillEmit:
// SM016, UML 2.5.1 14.2.3.8.3 / 14.2.3.6: a composite whose region has no FinalState never completes.
// A Warning: the machine is still generated and compiles.
//
// InvariantOnAPseudostateOrFinal_Should_ReportSM019:
// SM019, UML 2.5.1 14.5.9, 14.5.2.5: only a State that is not final owns invariants. Each form does
// not bind, so the interpreter names the rule.
//
// InvariantLambdaThatCaptures_Should_ReportSM020:
// SM020: an invariant is copied into a static method of the machine class, so a lambda that captures
// a local (here a parameter of Definition) cannot be read.
//
// Phase4RulesBuildEnforces_Should_ReportSM023:
// SM023: the rules Build() enforces for the new constructs.
//
// Hash_Should_ChangeWhenADeferralIsAdded:
// The definition hash covers the deferral, the invariant and the completion transition.
#endregion

using System.Text.RegularExpressions;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class Phase4Diagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Phase4Diagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Idle, Busy, Settle, Group, Step, Over, Failed, Out, End }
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
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .Defer<Back>()
            .On<Go>().GoTo(S.Busy).Done()
            .On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done())
          .State(S.Busy, b => b
            .Invariant(static ctx => ctx.Count >= 0, "NonNegative")
            .OnViolation().GoTo(S.Failed).Done()
            .On<Go>().GoTo(S.Settle).Done())
          .State(S.Settle, s => s
            .OnCompletion().GoTo(S.Group).Done())
          .State(S.Group, g => g
            .Initial(S.Step)
            .OnCompletion().GoTo(S.Out).Done()
            .State(S.Step, st => st.On<Go>().GoTo(S.Over).Done())
            .Final(S.Over))
          .State(S.Failed, f => f.On<Back>().GoTo(S.Idle).Done())
          .State(S.Out, o => o.On<Go>().GoTo(S.End).Done())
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

  public static async Task CleanPhase4Machine_Should_ReportNothingAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("private static bool Defers(");
    text.ShouldContain("private void RunCompletions()");
    text.ShouldContain("FirstViolatedInvariantOf");
    await Task.CompletedTask;
  }

  public static async Task DeferWithAnUnguardedTransitionOnTheSameType_Should_ReportSM014AndNotEmit()
  {
    string chain = With(".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done()", ".On<Back>().GoTo(S.Out).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM014");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldStartWith("Machine 'm': state 'Idle' defers Back but handles Back with an unguarded transition, which is always enabled");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeferWithAnElseTransitionOnTheSameType_Should_ReportSM014()
  {
    string chain = With
    (
      ".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done()",
      ".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done()\n.On<Back>().Else().GoTo(S.Out).Done()"
    );

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM014");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("state 'Idle' defers Back but handles Back with an Else transition");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeferWithAnElseTransitionIntoAJunction_Should_ReportSM014()
  {
    string chain = With
    (
      ".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done())",
      ".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done()\n.On<Back>().Else().GoToJunction(\"route\").Done())"
    ).Replace
    (
      ".Final(S.End)",
      ".Final(S.End)\n.Junction(\"route\")\n.When(static (ctx, _) => ctx.Count > 5, S.Out)\n.Else(S.Busy)\n.Done()",
      StringComparison.Ordinal
    );

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM014");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("state 'Idle' defers Back but handles Back with an Else transition");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeferWithAnUnguardedTransitionOnASupertype_Should_ReportSM014()
  {
    string chain = With(".Defer<Back>()", ".Defer<Job>()")
      .Replace(".On<Back>().When(static (ctx, _) => ctx.Count > 0).Internal().Done()", ".On<IWork>().GoTo(S.Out).Done()", StringComparison.Ordinal);
    string source = Machine(chain).Replace
    (
      "public sealed class Ctx",
      "public interface IWork : ISignal { }\npublic sealed record Job : IWork;\npublic sealed class Ctx",
      StringComparison.Ordinal
    );

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM014");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("state 'Idle' defers Job but handles IWork with an unguarded transition");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeferWithOnlyGuardedTransitionsOnTheSameType_Should_NotReportSM014()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM014");
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CompletionTransitionWithATrigger_Should_ReportSM015()
  {
    string chain = With(".OnCompletion().GoTo(S.Group).Done()", ".OnCompletion().On<Go>().GoTo(S.Group).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM015");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("a completion transition cannot have a trigger");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CompletionTransitionWithATwoParameterGuard_Should_ReportSM015()
  {
    string chain = With(".OnCompletion().GoTo(S.Group).Done()", ".OnCompletion().When((ctx, s) => true).GoTo(S.Group).Done()");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.First(static candidateDiagnostic => candidateDiagnostic.Id == "SM015");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("a completion transition cannot have a trigger");
    Message(diagnostic).ShouldContain("When(");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CompletionFromACompositeWithoutAFinalSubstate_Should_ReportSM016AndStillEmit()
  {
    string chain = With(".Final(S.Over)", string.Empty)
      .Replace(".State(S.Step, st => st.On<Go>().GoTo(S.Over).Done())", ".State(S.Step, st => st.On<Go>().GoTo(S.Out).Done())", StringComparison.Ordinal);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM016");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldStartWith("Machine 'm': state 'Group' has a completion transition, but its region has no final state");
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("private void RunCompletions()");
    await Task.CompletedTask;
  }

  public static async Task InvariantOnAPseudostateOrFinal_Should_ReportSM019()
  {
    const string Invariant = ".Invariant(static ctx => true, \"x\")";
    (string Chain, string Host)[] cases =
    [
      (With(".Initial(S.Idle)", $".Initial(S.Idle){Invariant}"), "the initial pseudostate"),
      (With(".Final(S.End)", $".Final(S.End){Invariant}"), "a final state"),
      (With(".Final(S.End)", $".Final(S.End)\n.Choice(\"pick\"){Invariant}"), "a choice or junction pseudostate"),
    ];

    foreach ((string chain, string host) in cases)
    {
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

      Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static candidateDiagnostic => candidateDiagnostic.Id == "SM019");
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      Message(diagnostic).ShouldContain($"an invariant is attached to {host}");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task InvariantLambdaThatCaptures_Should_ReportSM020()
  {
    string chain = With("static ctx => ctx.Count >= 0", "ctx => ctx.Count >= limit");
    string source = Machine(chain).Replace("Definition()", "Definition(int limit)", StringComparison.Ordinal);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM020");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("the invariant lambda uses 'limit' from outside the lambda");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task InvariantInstanceMethodGroup_Should_ReportSM020()
  {
    string chain = With("static ctx => ctx.Count >= 0", "Check");
    string source = Machine(chain)
      .Replace("public static StateMachineDefinition Definition()", "private bool Check(Ctx ctx) => ctx.Count >= 0;\n  public StateMachineDefinition Definition()", StringComparison.Ordinal);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static candidateDiagnostic => candidateDiagnostic.Id == "SM020");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("the invariant 'Check' is an instance method");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task Phase4RulesBuildEnforces_Should_ReportSM023()
  {
    (string Chain, string Expected)[] cases =
    [
      (With(".Defer<Back>()", ".Defer<Back>().Defer<Back>()"), "state 'Idle' already defers Back"),
      (
        With(".OnViolation()", ".Invariant(static ctx => ctx.Count < 100, \"NonNegative\").OnViolation()"),
        "state 'Busy' already has an invariant named 'NonNegative'"
      ),
      (
        With(".OnViolation().GoTo(S.Failed).Done()", ".OnViolation().Internal().Done()"),
        "the violation transition of state 'Busy' must leave it with .GoTo(state) or .GoToHistory(state)"
      ),
      (
        With(".OnViolation().GoTo(S.Failed).Done()", ".OnViolation().GoToLocal(S.Failed).Done()"),
        "the violation transition of state 'Busy' must leave it with .GoTo(state) or .GoToHistory(state)"
      ),
    ];

    foreach ((string chain, string expected) in cases)
    {
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

      ramaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM023").Select(Message).ShouldContain(message => message.Contains(expected), $"case {expected}");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenADeferralIsAdded()
  {
    string withDefer = HashOf(Clean);
    string withoutDefer = HashOf(With(".Defer<Back>()", string.Empty));

    withDefer.ShouldNotBe(withoutDefer);
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenAnInvariantNameChanges()
  {
    HashOf(With("\"NonNegative\"", "\"Renamed\"")).ShouldNotBe(HashOf(Clean));
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenACompletionTargetChanges()
  {
    HashOf(With(".OnCompletion().GoTo(S.Group).Done()", ".OnCompletion().GoTo(S.Out).Done()")).ShouldNotBe(HashOf(Clean));
    await Task.CompletedTask;
  }

  public static async Task OnInvariantViolated_Should_EmitTheSameHandlerAsOnViolation()
  {
    RamaniGeneratorRun explicitSignalRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(With(".OnViolation()", ".On<InvariantViolated>()")));
    explicitSignalRamaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    explicitSignalRamaniGeneratorRun.Errors.ShouldBeEmpty();
    explicitSignalRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString()
      .ShouldBe(RamaniGeneratorDriver.Run(Machine(Clean)).GeneratedSources.ShouldHaveSingleItem().SourceText.ToString());
    await Task.CompletedTask;
  }

  public static async Task ViolationWithoutAnInvariantInTheSubtree_Should_WarnAndEmit()
  {
    string chain = With(".Invariant(static ctx => ctx.Count >= 0, \"NonNegative\")", string.Empty);
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));
    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM032");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Busy'");
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();

    string nested = With(".OnViolation()", ".Initial(S.Inner).State(S.Inner, x => x.Invariant(static ctx => true, \"inner\")).OnViolation()")
      .Replace(".Invariant(static ctx => ctx.Count >= 0, \"NonNegative\")", string.Empty, StringComparison.Ordinal);
    RamaniGeneratorRun nestedRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(nested).Replace("Idle, Busy,", "Idle, Busy, Inner,", StringComparison.Ordinal));
    nestedRamaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM032");
    nestedRamaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    nestedRamaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ExitViaOnViolationOrFault_Should_ReportSM023()
  {
    foreach (string row in new[] { ".OnViolation()", ".On<InvariantViolated>()", ".OnFault()" })
    {
      string chain = With(".OnViolation().GoTo(S.Failed)", row + ".ExitVia(\"out\")")
        .Replace(".Initial(S.Idle)", ".ExitPoint(\"out\").Initial(S.Idle)", StringComparison.Ordinal);
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));
      Message(ramaniGeneratorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "SM023")).ShouldContain("exit point");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }
}
