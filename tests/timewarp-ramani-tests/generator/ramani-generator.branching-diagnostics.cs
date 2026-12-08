#region Purpose
// Generator diagnostics added by 060-004 (guards, internal transitions, choice and junction): one
// failing-input test per diagnostic (SM003 for guards and branches, SM005, SM006, SM013), the guard key of SM002,
// the new SM023 rules, and a clean branching machine that reports nothing and compiles.
#endregion
#region Design
// Same shape as ramani-generator.diagnostics.cs: each input is a minimal machine with one defect in
// `public sealed partial class M`. Errors suppress emission; the clean machine must emit code that
// compiles with the author's code.
//
// UnguardedBesideGuarded_Should_ReportSM003AndNotEmit:
// SM003, 14.2.3.9.3/14.2.3.9.4: an unguarded transition is always enabled, so beside a guarded
// sibling on the same trigger they provably overlap.
//
// ConstantTrueGuardBesideAnother_Should_ReportSM003:
// A literal `true` guard is as good as no guard: SM003 too.
//
// TwoDifferentGuards_Should_NotReportSM003:
// Two guarded siblings the generator cannot compare are not SM003; the run-time check covers them.
//
// SameGuardTwice_Should_ReportSM002:
// SM002 keys on (source, trigger, guard): the same guard twice, or two Else rows, are duplicates.
//
// GuardOrTriggerOnTheInitialTransition_Should_ReportSM005:
// SM005, 14.5.6.7 outgoing_from_initial: a guard or trigger on the initial transition. The chain
// does not compile (the builder has no such method); SM005 says why, and nothing else is reported.
//
// ChoiceOrJunctionWithoutElse_Should_ReportSM006AndNotEmit:
// SM006, 14.2.3.7: a choice or junction with no Else whose guards are not provably exhaustive.
//
// ChoiceWithASoleConstantTrueBranch_Should_NotReportSM006:
// A literal `true` branch that is the only non-else branch is provably exhaustive: no SM006, and
// the emitted choice compiles.
//
// ConstantTrueBranchBesideAnother_Should_ReportSM003AndNotEmit:
// SM003, 14.2.3.9.3/14.2.3.9.4 applied to branches (review 060-004 M1): a literal-`true` branch is
// always enabled, so beside another non-else branch the two provably overlap and Select would
// throw whenever the other guard holds. Two literal-`true` branches always throw. Not SM006 too.
//
// ImpureOrUnreadableGuards_Should_ReportSM013AndNotEmit:
// SM013: a guard that captures, reads an instance member, is an instance method or a delegate
// field, or is async.
//
// BuildRulesForBranching_Should_ReportSM023:
// SM023: the Build() rules this child adds, mirrored at compile time.
// A wrong target also leaves the real pseudostate without an incoming transition, so a chain
// may report a second SM023; every diagnostic is SM023 and one names the broken rule.
//
// StateReachedOnlyThroughAPseudostate_Should_NotReportSM001:
// SM001 reachability follows choice and junction branches: C is reached only through them.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class BranchingDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BranchingDiagnostics_Given_>();

  private static string Machine(string chain, string extra = "") => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { A, B, C }
    public sealed record Go(bool Ok) : ISignal;
    public sealed record Back : ISignal;
    public sealed class Ctx { public int Count { get; set; } public bool Flag { get; set; } }
    public static class Guards
    {
      public static bool IsOk(Ctx ctx, Go go) => go.Ok;
      public static bool Any(Ctx ctx, ISignal signal) => ctx.Flag;
    }
    {{extra}}

    public sealed partial class M
    {
      public bool InstanceFlag { get; set; }

      public static StateMachineDefinition Definition() =>
        {{chain}}
    }
    """;

  private const string Clean = """
    Machine.Named<S, Ctx>("m")
          .Initial(S.A)
          .State(S.A)
            .On<Go>().When(static (_, go) => go.Ok).GoTo(S.B).Effect(static (ctx, _) => ctx.Count++).Done()
            .On<Go>().Else().Internal().Done()
            .On<Back>().GoToChoice("pick").Done()
            .Done()
          .State(S.B)
            .On<Go>().When(Guards.IsOk).GoToJunction("route").Done()
            .On<Back>().GoTo(S.A).Done()
            .Done()
          .State(S.C)
            .On<Back>().GoTo(S.A).Done()
            .Done()
          .Choice("pick")
            .When(static (ctx, _) => ctx.Count > 1, S.C)
            .Else(S.B)
            .Done()
          .Junction("route")
            .When(Guards.Any, S.C)
            .Else(S.A)
            .Done()
          .Build();
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string Spanned(Diagnostic diagnostic) =>
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);

  public static async Task CleanBranchingMachine_Should_ReportNothingAndCompile()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Clean));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    string text = run.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("private bool FireAOnGo(global::Demo.Go signal)");
    text.ShouldContain("private global::Demo.S SelectPick(global::TimeWarp.Ramani.ISignal signal)");
    text.ShouldContain("private bool SelectRoute(global::TimeWarp.Ramani.ISignal signal, out global::Demo.S target)");
    text.ShouldContain("bool enabled0 = global::Demo.Guards.IsOk(MachineContext, signal) && SelectRoute(signal, out target0);");
    await Task.CompletedTask;
  }

  public static async Task UnguardedBesideGuarded_Should_ReportSM003AndNotEmit()
  {
    string chain = Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().Internal().Done()", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = run.SingleDiagnostic("SM003");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldStartWith("Machine 'm': state 'A' has an unguarded transition on Go beside 1 other transition(s) on Go");
    Message(diagnostic).ShouldContain("mark the fallback .Else()");
    Spanned(diagnostic).ShouldBe("On<Go>()");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ConstantTrueGuardBesideAnother_Should_ReportSM003()
  {
    string chain = Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().When(static (_, _) => true).Internal().Done()", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain));

    run.SingleDiagnostic("SM003");
    await Task.CompletedTask;
  }

  public static async Task TwoDifferentGuards_Should_NotReportSM003()
  {
    string chain = Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().When(static (ctx, _) => ctx.Flag).Internal().Done()", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain));

    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    run.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("if ((enabled0 ? 1 : 0) + (enabled1 ? 1 : 0) > 1)");
    await Task.CompletedTask;
  }

  public static async Task SameGuardTwice_Should_ReportSM002()
  {
    string sameGuard = Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().When(static (_, go) => go.Ok).Internal().Done()", StringComparison.Ordinal);
    string twoElse = Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().Else().Internal().Done().On<Go>().Else().GoTo(S.C).Done()", StringComparison.Ordinal);

    RamaniGeneratorRun guardRun = RamaniGeneratorDriver.Run(Machine(sameGuard));
    RamaniGeneratorRun elseRun = RamaniGeneratorDriver.Run(Machine(twoElse));

    Message(guardRun.SingleDiagnostic("SM002")).ShouldBe("Machine 'm': state 'A' already has a transition on Go with the same guard (go.Ok) (to 'B'); this one targets 'A, internal'");
    Message(elseRun.SingleDiagnostic("SM002")).ShouldContain("with the same guard (else)");
    await Task.CompletedTask;
  }

  public static async Task GuardOrTriggerOnTheInitialTransition_Should_ReportSM005()
  {
    string guarded = Clean.Replace(".Initial(S.A)", ".Initial(S.A).When(static (_, _) => true)", StringComparison.Ordinal);
    string triggered = Clean.Replace(".Initial(S.A)", ".Initial(S.A).On<Go>()", StringComparison.Ordinal);

    RamaniGeneratorRun guardRun = RamaniGeneratorDriver.Run(Machine(guarded));
    RamaniGeneratorRun triggerRun = RamaniGeneratorDriver.Run(Machine(triggered));

    Diagnostic guard = guardRun.SingleDiagnostic("SM005");
    guard.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(guard).ShouldStartWith("Machine 'm': the initial transition cannot have a guard ('When')");
    Message(guard).ShouldContain("outgoing_from_initial");
    Message(triggerRun.SingleDiagnostic("SM005")).ShouldStartWith("Machine 'm': the initial transition cannot have a trigger ('On<Go>')");
    guardRun.GeneratedSources.ShouldBeEmpty();
    triggerRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ChoiceOrJunctionWithoutElse_Should_ReportSM006AndNotEmit()
  {
    string choice = Clean.Replace(".Else(S.B)", string.Empty, StringComparison.Ordinal);
    string junction = Clean.Replace(".Else(S.A)", string.Empty, StringComparison.Ordinal);

    RamaniGeneratorRun choiceRun = RamaniGeneratorDriver.Run(Machine(choice));
    RamaniGeneratorRun junctionRun = RamaniGeneratorDriver.Run(Machine(junction));

    Diagnostic choiceDiagnostic = choiceRun.SingleDiagnostic("SM006");
    choiceDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(choiceDiagnostic).ShouldStartWith("Machine 'm': choice 'pick' has no .Else(state)");
    Message(choiceDiagnostic).ShouldContain("ill formed");
    Spanned(choiceDiagnostic).ShouldBe("Choice(\"pick\")");
    Message(junctionRun.SingleDiagnostic("SM006")).ShouldContain("junction 'route'");
    choiceRun.GeneratedSources.ShouldBeEmpty();
    junctionRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ChoiceWithASoleConstantTrueBranch_Should_NotReportSM006()
  {
    string chain = Clean
      .Replace(".When(static (ctx, _) => ctx.Count > 1, S.C)", string.Empty, StringComparison.Ordinal)
      .Replace(".Else(S.B)", ".When(static (_, _) => true, S.B)", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain));

    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    run.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("private global::Demo.S SelectPick(global::TimeWarp.Ramani.ISignal signal)");
    await Task.CompletedTask;
  }

  public static async Task ConstantTrueBranchBesideAnother_Should_ReportSM003AndNotEmit()
  {
    string choice = Clean.Replace(".Else(S.B)", ".When(static (_, _) => true, S.B)", StringComparison.Ordinal);
    string junction = Clean.Replace(".Else(S.A)", ".When(static (_, _) => true, S.A)", StringComparison.Ordinal);
    string twoTrue = choice.Replace(".When(static (ctx, _) => ctx.Count > 1, S.C)", ".When(static (_, _) => true, S.C)", StringComparison.Ordinal);

    RamaniGeneratorRun choiceRun = RamaniGeneratorDriver.Run(Machine(choice));
    RamaniGeneratorRun junctionRun = RamaniGeneratorDriver.Run(Machine(junction));
    RamaniGeneratorRun twoTrueRun = RamaniGeneratorDriver.Run(Machine(twoTrue));

    Diagnostic choiceDiagnostic = choiceRun.SingleDiagnostic("SM003");
    choiceDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(choiceDiagnostic).ShouldStartWith("Machine 'm': choice 'pick' has a branch to 'B' whose guard is always true beside 1 other guarded branch(es), so they overlap");
    Message(choiceDiagnostic).ShouldContain("Make the always-true branch .Else(state)");
    Spanned(choiceDiagnostic).ShouldStartWith("When(static (_, _) => true, S.B)");
    Message(junctionRun.SingleDiagnostic("SM003")).ShouldStartWith("Machine 'm': junction 'route' has a branch to 'A' whose guard is always true");
    Message(twoTrueRun.SingleDiagnostic("SM003")).ShouldStartWith("Machine 'm': choice 'pick' has a branch to 'C' whose guard is always true");
    choiceRun.GeneratorDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "SM006");
    choiceRun.GeneratedSources.ShouldBeEmpty();
    junctionRun.GeneratedSources.ShouldBeEmpty();
    twoTrueRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ImpureOrUnreadableGuards_Should_ReportSM013AndNotEmit()
  {
    const string Fields = """
      public static class GuardFields
      {
        public static System.Func<Ctx, Go, bool> Field = static (_, go) => go.Ok;
      }
      """;
    string instanceMember = Clean.Replace("When(static (_, go) => go.Ok)", "When((_, go) => go.Ok && InstanceFlag)", StringComparison.Ordinal);
    string field = Clean.Replace("When(static (_, go) => go.Ok)", "When(GuardFields.Field)", StringComparison.Ordinal);
    string branch = Clean.Replace(".When(Guards.Any, S.C)", ".When((ctx, _) => ctx.Flag == InstanceFlag, S.C)", StringComparison.Ordinal);

    RamaniGeneratorRun instanceRun = RamaniGeneratorDriver.Run(Machine(instanceMember).Replace("public static StateMachineDefinition", "public StateMachineDefinition", StringComparison.Ordinal));
    RamaniGeneratorRun fieldRun = RamaniGeneratorDriver.Run(Machine(field, Fields));
    RamaniGeneratorRun branchRun = RamaniGeneratorDriver.Run(Machine(branch).Replace("public static StateMachineDefinition", "public StateMachineDefinition", StringComparison.Ordinal));

    Diagnostic instance = instanceRun.SingleDiagnostic("SM013");
    instance.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(instance).ShouldContain("the guard lambda uses 'InstanceFlag' from outside the lambda");
    Message(fieldRun.SingleDiagnostic("SM013")).ShouldContain("the guard 'GuardFields.Field' must be a static method or a non-capturing lambda");
    Message(branchRun.SingleDiagnostic("SM013")).ShouldContain("uses 'InstanceFlag'");
    instanceRun.GeneratedSources.ShouldBeEmpty();
    fieldRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CapturedLocalInAGuard_Should_ReportSM013()
  {
    const string Source = """
      using TimeWarp.Ramani;

      namespace Demo;

      public enum S { A, B }
      public sealed record Go : ISignal;
      public sealed class Ctx { public int Count { get; set; } }

      public sealed partial class M
      {
        public static StateMachineDefinition Definition()
        {
          int limit = 2;
          return Machine.Named<S, Ctx>("m")
            .Initial(S.A)
            .State(S.A).On<Go>().When((ctx, _) => ctx.Count < limit).GoTo(S.B).Done().Done()
            .State(S.B).On<Go>().GoTo(S.A).Done().Done()
            .Build();
        }
      }
      """;

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source);

    Message(run.SingleDiagnostic("SM013")).ShouldContain("uses 'limit'");
    await Task.CompletedTask;
  }

  public static async Task BuildRulesForBranching_Should_ReportSM023()
  {
    string[] chains =
    [
      Clean.Replace(".On<Go>().Else().Internal().Done()", ".On<Go>().Else().Internal().GoTo(S.C).Done()", StringComparison.Ordinal),
      Clean.Replace("When(static (_, go) => go.Ok)", "When(static (_, go) => go.Ok).Else()", StringComparison.Ordinal),
      Clean.Replace("GoToChoice(\"pick\")", "GoToChoice(\"missing\")", StringComparison.Ordinal),
      Clean.Replace("GoToJunction(\"route\")", "GoToChoice(\"route\")", StringComparison.Ordinal),
      Clean.Replace(".Else(S.B)", ".Else(S.B).Else(S.C)", StringComparison.Ordinal),
      Clean.Replace(".On<Back>().GoToChoice(\"pick\").Done()", ".On<Back>().GoTo(S.B).Done()", StringComparison.Ordinal),
      Clean.Replace("Choice(\"pick\")", "Choice(\"C\")", StringComparison.Ordinal).Replace("GoToChoice(\"pick\")", "GoToChoice(\"C\")", StringComparison.Ordinal),
    ];
    string[] expected =
    [
      "is internal",
      "already has a guard",
      "not a declared choice",
      "not a declared choice",
      "at most one outgoing",
      "choice_vertex",
      "members_distinguishable",
    ];

    for (int i = 0; i < chains.Length; i++)
    {
      RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chains[i]));
      run.GeneratorDiagnosticIds.ShouldAllBe(static id => id == "SM023", $"chain {i}");
      run.GeneratorDiagnostics.Select(Message).ShouldContain(message => message.Contains(expected[i], StringComparison.Ordinal), $"chain {i}");
      run.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task StateReachedOnlyThroughAPseudostate_Should_NotReportSM001()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Clean));

    run.GeneratorDiagnosticIds.ShouldNotContain("SM001");
    await Task.CompletedTask;
  }
}
