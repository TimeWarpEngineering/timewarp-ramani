#region Purpose
// Generator diagnostics: one failing-input test per diagnostic (SM001, SM002, SM003, SM004, SM010,
// SM012, SM022, SM023), plus a clean machine that reports nothing.
#endregion
#region Design
// Each input is a minimal machine with exactly one defect, wrapped by Machine(...) in a
// `public sealed partial class M` so placement is valid. Errors suppress emission; warnings do not.
//
// IncomparableTriggersInOneState_Should_ReportSM003AndNotEmit:
// UML 2.5.1 14.2.3.9.3/14.2.3.9.4: `Both` enables both transitions of A, and they have no
// priority difference. Ramani fails fast instead of picking by arm order (review 060-002 M1).
//
// ComparableOrSeparateTriggers_Should_NotReportSM003:
// A listed subtype and its listed supertype in one state are ordered: the most specific wins, so
// no SM003. Two interfaces in different states never conflict.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class Diagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<Diagnostics_Given_>();

  private static string Machine(string chain, string container = "public sealed partial class M", string extra = "") => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { A, B, C, Alias = 0 }
    public sealed record Go : ISignal;
    public sealed record Back : ISignal;
    public sealed class Ctx { public int Count { get; set; } }
    {{extra}}

    {{container}}
    {
      public int InstanceCount { get; set; }

      public static StateMachineDefinition Definition() =>
        {{chain}}
    }
    """;

  private const string Chain = """
    Machine.Named<S, Ctx>("m")
          .Initial(S.A)
          .State(S.A).On<Go>().GoTo(S.B).Done().Done()
          .State(S.B).On<Back>().GoTo(S.A).Done().Done()
          .Build();
    """;

  public static async Task CleanMachine_Should_ReportNothingAndEmit()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    run.GeneratedSources.Length.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task UnreachableState_Should_ReportSM001AndStillEmit()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Build()", ".State(S.C).On<Go>().GoTo(S.A).Done().Done().Build()", StringComparison.Ordinal)));

    Diagnostic diagnostic = run.SingleDiagnostic("SM001");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'C'");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).ShouldBe("State(S.C)");
    run.GeneratedSources.Length.ShouldBe(1);
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DuplicateTransition_Should_ReportSM002AndNotEmit()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".On<Go>().GoTo(S.B).Done()", ".On<Go>().GoTo(S.B).Done().On<Go>().GoTo(S.A).Done()", StringComparison.Ordinal)));

    Diagnostic diagnostic = run.SingleDiagnostic("SM002");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("Machine 'm': state 'A' already has a transition on Go (to 'B'); this one targets 'A'");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  private const string SignalInterfaces = """
    public interface IFirst : ISignal { }
    public interface ISecond : ISignal { }
    public sealed record Both : IFirst, ISecond;
    """;

  public static async Task IncomparableTriggersInOneState_Should_ReportSM003AndNotEmit()
  {
    string chain = Chain.Replace(".On<Go>().GoTo(S.B).Done()", ".On<IFirst>().GoTo(S.B).Done().On<ISecond>().GoTo(S.A).Done()", StringComparison.Ordinal);
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain, extra: SignalInterfaces));

    Diagnostic diagnostic = run.SingleDiagnostic("SM003");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldStartWith("Machine 'm': state 'A' has transitions on Demo.IFirst and on Demo.ISecond");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).ShouldBe("On<ISecond>()");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ComparableOrSeparateTriggers_Should_NotReportSM003()
  {
    string chain = Chain
      .Replace(".On<Go>().GoTo(S.B).Done()", ".On<IFirst>().GoTo(S.B).Done().On<Both>().GoTo(S.A).Done()", StringComparison.Ordinal)
      .Replace(".On<Back>().GoTo(S.A).Done()", ".On<ISecond>().GoTo(S.A).Done()", StringComparison.Ordinal);
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain, extra: SignalInterfaces));

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    string text = run.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("IFirstSignalId when signal is global::Demo.ISecond => ISecondSignalId,");
    text.ShouldContain("BothSignalId when signal is global::Demo.IFirst => IFirstSignalId,");
    await Task.CompletedTask;
  }

  public static async Task NoInitial_Should_ReportSM004AndNotEmit()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Initial(S.A)", string.Empty, StringComparison.Ordinal)));

    run.SingleDiagnostic("SM004").Severity.ShouldBe(DiagnosticSeverity.Error);
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeadEndState_Should_ReportSM010()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".State(S.B).On<Back>().GoTo(S.A).Done().Done()", ".State(S.B).Done()", StringComparison.Ordinal)));

    Diagnostic diagnostic = run.SingleDiagnostic("SM010");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'B'");
    run.GeneratedSources.Length.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task FinalStateWithoutTransitions_Should_NotReportSM010()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".State(S.B).On<Back>().GoTo(S.A).Done().Done()", ".Final(S.B)", StringComparison.Ordinal)));

    run.GeneratorDiagnostics.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UnrecognizedCall_Should_ReportSM012AndNotEmit()
  {
    const string Extension = """
      public static class MachineExtensions
      {
        public static StateMachineBuilder<S, Ctx> WithStandardStates(this StateMachineBuilder<S, Ctx> builder) => builder;
      }
      """;
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Initial(S.A)", ".Initial(S.A).WithStandardStates()", StringComparison.Ordinal), extra: Extension));

    Diagnostic diagnostic = run.SingleDiagnostic("SM012");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'WithStandardStates' is not a Ramani builder call");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NonConstantArguments_Should_ReportSM012()
  {
    const string Fields = """
      public static class Values
      {
        public static S Start = S.A;
        public static string Name = "m";
        public static System.Action<Ctx> Behavior = static _ => { };
      }
      """;
    string chain = Chain
      .Replace("Named<S, Ctx>(\"m\")", "Named<S, Ctx>(Values.Name)", StringComparison.Ordinal)
      .Replace(".Initial(S.A)", ".Initial(Values.Start)", StringComparison.Ordinal)
      .Replace(".State(S.B)", ".State(S.B).Entry(Values.Behavior)", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(chain, extra: Fields));

    run.GeneratorDiagnosticIds.ShouldBe(["SM012", "SM012", "SM012"]);
    string[] messages = run.GeneratorDiagnostics.Select(static d => d.GetMessage(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    messages[0].ShouldContain("compile-time constant");
    messages[1].ShouldContain("'Values.Start' is not a member of S");
    messages[2].ShouldContain("'Values.Behavior' must be a static method or a non-capturing lambda");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task LambdaUsingAnInstanceMember_Should_ReportSM012()
  {
    string chain = Chain.Replace(".State(S.B)", ".State(S.B).Entry(ctx => ctx.Count = InstanceCount)", StringComparison.Ordinal);
    string source = Machine(chain).Replace("public static StateMachineDefinition", "public StateMachineDefinition", StringComparison.Ordinal);

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(source);

    run.SingleDiagnostic("SM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("uses 'InstanceCount' from outside the lambda");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CapturedLocal_Should_ReportSM012()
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
          int step = 2;
          return Machine.Named<S, Ctx>("m")
            .Initial(S.A)
            .State(S.A).Entry(ctx => ctx.Count += step).On<Go>().GoTo(S.B).Done().Done()
            .State(S.B).On<Go>().GoTo(S.A).Done().Done()
            .Build();
        }
      }
      """;

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Source);

    run.SingleDiagnostic("SM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("uses 'step'");
    await Task.CompletedTask;
  }

  public static async Task NonPartialContainer_Should_ReportSM022WarningAndNotEmit()
  {
    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(Machine(Chain, container: "public sealed class M"));

    Diagnostic diagnostic = run.SingleDiagnostic("SM022");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is not partial");
    run.GeneratedSources.ShouldBeEmpty();
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task StaticOrStructContainer_Should_ReportSM022()
  {
    RamaniGeneratorRun staticRun = RamaniGeneratorDriver.Run(Machine(Chain, container: "public static partial class M"));
    RamaniGeneratorRun structRun = RamaniGeneratorDriver.Run(Machine(Chain, container: "public partial struct M"));

    staticRun.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is static");
    structRun.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is not a class");
    staticRun.GeneratedSources.ShouldBeEmpty();
    structRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task SecondChainInOneType_Should_ReportSM022AndEmitTheFirst()
  {
    string source = Machine(Chain).Replace
    (
      "public int InstanceCount",
      $"public static StateMachineDefinition Second() => {Chain}\n  public int InstanceCount",
      StringComparison.Ordinal
    );

    RamaniGeneratorRun run = RamaniGeneratorDriver.Run(source);

    run.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("already has a machine chain");
    run.GeneratedSources.Length.ShouldBe(1);
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DuplicateStateOrUndeclaredTarget_Should_ReportSM023()
  {
    RamaniGeneratorRun duplicate = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Build()", ".State(S.Alias).Done().Build()", StringComparison.Ordinal)));
    RamaniGeneratorRun undeclared = RamaniGeneratorDriver.Run(Machine(Chain.Replace("GoTo(S.A)", "GoTo(S.C)", StringComparison.Ordinal)));
    RamaniGeneratorRun noTarget = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".On<Back>().GoTo(S.A).Done()", ".On<Back>().Done()", StringComparison.Ordinal)));

    duplicate.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("members_distinguishable");
    undeclared.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("transition_vertices");
    noTarget.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("has no target");
    duplicate.GeneratedSources.ShouldBeEmpty();
    undeclared.GeneratedSources.ShouldBeEmpty();
    noTarget.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
