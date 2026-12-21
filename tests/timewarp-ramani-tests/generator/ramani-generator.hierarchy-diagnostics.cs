#region Purpose
// Generator diagnostics added by 060-006 (composite states and history): one failing-input test per
// diagnostic (SM007 in both forms, SM008, SM004 for a composite's region), the hierarchy rules the
// run-time Build() enforces (SM023), unreadable configure lambdas (SM012), the hierarchy-aware SM001
// and SM010, and a clean hierarchical machine that reports nothing and compiles.
#endregion
#region Design
// Same shape as ramani-generator.branching-diagnostics.cs: each input is the Clean machine with one
// defect, in `public sealed partial class M`. Errors suppress emission; the clean machine must emit
// code that compiles with the author's code.
//
// HistoryOnASimpleState_Should_ReportSM007AndNotEmit:
// SM007, UML 2.5.1 14.2.3.7: history on a state with no substates.
//
// HistoryOnTheMachine_Should_ReportSM007:
// SM007 on the machine builder: the call does not bind (the top region has no history), and the
// interpreter names the rule instead of leaving a bare CS1061.
//
// HistoryWithoutDefault_Should_ReportSM008AndStillEmit:
// SM008, UML 2.5.1 14.2.3.4.5: history without a default falls back to default entry. A Warning:
// the machine still generates.
//
// CompositeWithoutInitial_Should_ReportSM004AtTheState:
// SM004, UML 2.5.1 14.2.3.2 / 14.2.3.4.5: a composite's region with no initial pseudostate.
//
// HierarchyRulesBuildEnforces_Should_ReportSM023:
// SM023: the rules Build() enforces for hierarchy.
//
// UnreadableConfigureLambda_Should_ReportSM012:
// SM012: a configure argument the generator cannot read as a chain on the lambda parameter.
//
// NestedStatesUnderAHandlingContainer_Should_NotReportSM010OrSM001:
// SM010 with hierarchy: a substate with no transitions of its own is not a dead end when a
// container handles signals (B: Top handles Go); SM001: nested states reached by default entry,
// explicit entry and history are reachable.
//
// NestedDeadEnd_Should_ReportSM010:
// SM010 still fires for a nested state when no container handles anything.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class HierarchyDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<HierarchyDiagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Top, A, A1, A2, B, Out }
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
            .Initial(S.A)
            .History(HistoryKind.Deep, @default: S.A2)
            .On<Go>().GoTo(S.Out).Done()
            .State(S.A, a => a
              .Initial(S.A1)
              .On<Back>().GoToLocal(S.A2).Done()
              .State(S.A1, a1 => a1.On<Go>().GoTo(S.A2).Done())
              .State(S.A2, a2 => a2.Entry(static ctx => ctx.Count--)))
            .State(S.B, b => b.Entry(static ctx => ctx.Count++)))
          .State(S.Out, o => o
            .On<Back>().GoToHistory(S.Top).Done()
            .On<Go>().GoTo(S.B).Done())
          .Build();
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string Spanned(Diagnostic diagnostic) =>
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);

  private static string With(string from, string to)
  {
    Clean.ShouldContain(from);
    return Clean.Replace(from, to, StringComparison.Ordinal);
  }

  public static async Task CleanHierarchicalMachine_Should_ReportNothingAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("private static global::Demo.S? ParentOf(global::Demo.S state) => state switch");
    text.ShouldContain("private void EnterHistory_Top()");
    text.ShouldContain("ExitBelow(global::Demo.S.A, leaf);");
    await Task.CompletedTask;
  }

  public static async Task HistoryOnASimpleState_Should_ReportSM007AndNotEmit()
  {
    string chain = With(".State(S.B, b => b.Entry(static ctx => ctx.Count++))", ".State(S.B, b => b.History(HistoryKind.Shallow).Entry(static ctx => ctx.Count++))");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM007");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldBe
    (
      "Machine 'm': a history pseudostate is declared in state 'B', which has no substates; a history Pseudostate can only be defined " +
      "for composite States (UML 2.5.1 14.2.3.7)"
    );
    Spanned(diagnostic).ShouldBe("History(HistoryKind.Shallow)");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task HistoryOnTheMachine_Should_ReportSM007()
  {
    string chain = With(".Initial(S.Top)\n", ".Initial(S.Top)\n      .History(HistoryKind.Deep)\n");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM007");
    Message(diagnostic).ShouldContain("declared in the top region of the machine");
    Spanned(diagnostic).ShouldBe("History(HistoryKind.Deep)");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task HistoryWithoutDefault_Should_ReportSM008AndStillEmit()
  {
    string chain = With(".History(HistoryKind.Deep, @default: S.A2)", ".History(HistoryKind.Deep)");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM008");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldStartWith("Machine 'm': the deep history of 'Top' has no default; on the first history entry, or after a final substate, default entry enters 'A'");
    Spanned(diagnostic).ShouldBe("History(HistoryKind.Deep)");
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("EnterInitial_Top();\n        return;");
    await Task.CompletedTask;
  }

  public static async Task CompositeWithoutInitial_Should_ReportSM004AtTheState()
  {
    string chain = With(".Initial(S.A1)\n", "\n");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM004");
    Message(diagnostic).ShouldStartWith("Machine 'm': the region of composite state 'A' has no initial pseudostate");
    Spanned(diagnostic).ShouldStartWith("State(S.A, a => a");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task HierarchyRulesBuildEnforces_Should_ReportSM023()
  {
    (string From, string To, string Expected)[] cases =
    [
      (".Initial(S.A1)\n", ".Initial(S.B)\n", "the initial pseudostate of 'A' targets 'B', which is not a direct substate of it"),
      (".Initial(S.Top)\n", ".Initial(S.A)\n", "the initial pseudostate targets 'A', which is a substate of 'Top'"),
      ("@default: S.A2", "@default: S.Out", "the default history transition of 'Top' targets 'Out', which is not a state inside it"),
      (".GoToHistory(S.Top)", ".GoToHistory(S.A)", "targets the history of 'A', which is not a composite state with a .History(...) pseudostate"),
      (".GoToLocal(S.A2)", ".GoToLocal(S.B)", "the local transition from 'A' on Back targets 'B', which is not a state inside 'A'"),
      ("a1.On<Go>().GoTo(S.A2).Done())", "a1.On<Go>().GoTo(S.A2))", "the transition on Go in state 'A1' is not completed with .Done()"),
      ("b.Entry(static ctx => ctx.Count++))", "b.Entry(static ctx => ctx.Count++).Done())", "state 'B' is configured by a lambda and is completed when the lambda returns"),
      (
        ".State(S.B, b => b.Entry(static ctx => ctx.Count++))",
        ".State(S.B, b => { b.On<Go>().GoTo(S.Out); b.On<Back>().GoTo(S.A).Done(); })",
        "the transition on Go in state 'B' is not completed with .Done()"
      ),
    ];

    foreach ((string from, string to, string expected) in cases)
    {
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(With(from, to)));

      ramaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM023").Select(Message).ShouldContain(message => message.Contains(expected), $"case {to}");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task UnreadableConfigureLambda_Should_ReportSM012()
  {
    string[] chains =
    [
      With(".State(S.B, b => b.Entry(static ctx => ctx.Count++))", ".State(S.B, Configure)"),
      With(".State(S.B, b => b.Entry(static ctx => ctx.Count++))", ".State(S.B, b => { if (b is null) { } })"),
    ];

    foreach (string chain in chains)
    {
      string source = Machine(chain).Replace(
        "public sealed partial class M\n{",
        "public sealed partial class M\n{\n  private static void Configure(StateBuilder<S, Ctx> b) { }\n",
        StringComparison.Ordinal);
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

      ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldContain("SM012");
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task NestedStatesUnderAHandlingContainer_Should_NotReportSM010OrSM001()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Clean));

    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM010");
    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldNotContain("SM001");
    await Task.CompletedTask;
  }

  public static async Task NestedDeadEnd_Should_ReportSM010()
  {
    string chain = With(".On<Go>().GoTo(S.Out).Done()\n", "\n");

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain));

    ramaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM010").ShouldHaveSingleItem().GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("state 'B'");
    await Task.CompletedTask;
  }
}
