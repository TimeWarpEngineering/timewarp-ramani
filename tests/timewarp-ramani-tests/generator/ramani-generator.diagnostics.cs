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
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.Length.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task UnreachableState_Should_ReportSM001AndStillEmit()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Build()", ".State(S.C).On<Go>().GoTo(S.A).Done().Done().Build()", StringComparison.Ordinal)));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM001");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'C'");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).ShouldBe("State(S.C)");
    ramaniGeneratorRun.GeneratedSources.Length.ShouldBe(1);
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DuplicateTransition_Should_ReportSM002AndNotEmit()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".On<Go>().GoTo(S.B).Done()", ".On<Go>().GoTo(S.B).Done().On<Go>().GoTo(S.A).Done()", StringComparison.Ordinal)));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM002");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldBe("Machine 'm': state 'A' already has a transition on Go (to 'B'); this one targets 'A'");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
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
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain, extra: SignalInterfaces));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM003");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldStartWith("Machine 'm': state 'A' has transitions on Demo.IFirst and on Demo.ISecond");
    diagnostic.Location.SourceTree.ShouldNotBeNull().ToString().Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length).ShouldBe("On<ISecond>()");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ComparableOrSeparateTriggers_Should_NotReportSM003()
  {
    string chain = Chain
      .Replace(".On<Go>().GoTo(S.B).Done()", ".On<IFirst>().GoTo(S.B).Done().On<Both>().GoTo(S.A).Done()", StringComparison.Ordinal)
      .Replace(".On<Back>().GoTo(S.A).Done()", ".On<ISecond>().GoTo(S.A).Done()", StringComparison.Ordinal);
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain, extra: SignalInterfaces));

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    text.ShouldContain("IFirstSignalId when signal is global::Demo.ISecond => ISecondSignalId,");
    text.ShouldContain("BothSignalId when signal is global::Demo.IFirst => IFirstSignalId,");
    await Task.CompletedTask;
  }

  public static async Task NoInitial_Should_ReportSM004AndNotEmit()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Initial(S.A)", string.Empty, StringComparison.Ordinal)));

    ramaniGeneratorRun.SingleDiagnostic("SM004").Severity.ShouldBe(DiagnosticSeverity.Error);
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DeadEndState_Should_ReportSM010()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".State(S.B).On<Back>().GoTo(S.A).Done().Done()", ".State(S.B).Done()", StringComparison.Ordinal)));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM010");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'B'");
    ramaniGeneratorRun.GeneratedSources.Length.ShouldBe(1);
    await Task.CompletedTask;
  }

  public static async Task FinalStateWithoutTransitions_Should_NotReportSM010()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".State(S.B).On<Back>().GoTo(S.A).Done().Done()", ".Final(S.B)", StringComparison.Ordinal)));

    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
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
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Initial(S.A)", ".Initial(S.A).WithStandardStates()", StringComparison.Ordinal), extra: Extension));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM012");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'WithStandardStates' is not a Ramani builder call");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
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

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(chain, extra: Fields));

    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["SM012", "SM012", "SM012"]);
    string[] messages = ramaniGeneratorRun.GeneratorDiagnostics.Select(static diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    messages[0].ShouldContain("compile-time constant");
    messages[1].ShouldContain("'Values.Start' is not a member of S");
    messages[2].ShouldContain("'Values.Behavior' must be a static method or a non-capturing lambda");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task LambdaUsingAnInstanceMember_Should_ReportSM012()
  {
    string chain = Chain.Replace(".State(S.B)", ".State(S.B).Entry(ctx => ctx.Count = InstanceCount)", StringComparison.Ordinal);
    string source = Machine(chain).Replace("public static StateMachineDefinition", "public StateMachineDefinition", StringComparison.Ordinal);

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    ramaniGeneratorRun.SingleDiagnostic("SM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("uses 'InstanceCount' from outside the lambda");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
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

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Source);

    ramaniGeneratorRun.SingleDiagnostic("SM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("uses 'step'");
    await Task.CompletedTask;
  }

  public static async Task NonPartialContainer_Should_ReportSM022WarningAndNotEmit()
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain, container: "public sealed class M"));

    Diagnostic diagnostic = ramaniGeneratorRun.SingleDiagnostic("SM022");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is not partial");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task StaticOrStructContainer_Should_ReportSM022()
  {
    RamaniGeneratorRun staticRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain, container: "public static partial class M"));
    RamaniGeneratorRun structRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain, container: "public partial struct M"));

    staticRamaniGeneratorRun.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is static");
    structRamaniGeneratorRun.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'M' is not a class");
    staticRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    structRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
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

    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);

    ramaniGeneratorRun.SingleDiagnostic("SM022").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("already has a machine chain");
    ramaniGeneratorRun.GeneratedSources.Length.ShouldBe(1);
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task DuplicateStateOrUndeclaredTarget_Should_ReportSM023()
  {
    RamaniGeneratorRun duplicateRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".Build()", ".State(S.Alias).Done().Build()", StringComparison.Ordinal)));
    RamaniGeneratorRun undeclaredRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace("GoTo(S.A)", "GoTo(S.C)", StringComparison.Ordinal)));
    RamaniGeneratorRun noTargetRamaniGeneratorRun = RamaniGeneratorDriver.Run(Machine(Chain.Replace(".On<Back>().GoTo(S.A).Done()", ".On<Back>().Done()", StringComparison.Ordinal)));

    duplicateRamaniGeneratorRun.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("members_distinguishable");
    undeclaredRamaniGeneratorRun.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("transition_vertices");
    noTargetRamaniGeneratorRun.SingleDiagnostic("SM023").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("has no target");
    duplicateRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    undeclaredRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    noTargetRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task UncopyableBehaviors_Should_ReportSM012()
  {
    (string Entry, string Expected)[] cases =
    [
      ("Save", "async void"),
      ("ctx => Log<int>(ctx)", "uses 'Log'"),
      ("ctx => Local<int>(ctx)", "uses 'Local'"),
      ("Helper.Save", "file-local"),
      ("ctx => Helper.Save(ctx)", "file-local"),
      ("ctx => ctx.Count = ctx is { Next.Count: limit } ? 1 : 0", "uses 'limit'"),
    ];

    foreach ((string entry, string expected) in cases)
    {
      string chain = Chain.Replace(".State(S.B)", $".State(S.B).Entry({entry})", StringComparison.Ordinal);
      string source = Machine(chain, extra: "file static class Helper { public static void Save(Ctx ctx) { } }")
        .Replace("public int Count", "public Ctx Next => this; public int Count", StringComparison.Ordinal)
        .Replace("public static StateMachineDefinition Definition() =>", """
          private static async void Save(Ctx ctx) => await System.Threading.Tasks.Task.Yield();
          private void Log<T>(Ctx ctx) { }
          public StateMachineDefinition Definition()
          {
            const int limit = 1;
            static void Local<T>(Ctx ctx) { }
            return
          """, StringComparison.Ordinal)
        .Replace(".Build();", ".Build(); }", StringComparison.Ordinal);
      RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
      ramaniGeneratorRun.SingleDiagnostic("SM012").GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain(expected);
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
      ramaniGeneratorRun.Errors.ShouldBeEmpty();
    }

    await Task.CompletedTask;
  }

  public static async Task ExtendedPropertyPattern_Should_CompileWithoutACapture()
  {
    string chain = Chain.Replace(".On<Go>()", ".On<Go>().When((ctx, _) => ctx is { Next.Count: > 0 })", StringComparison.Ordinal);
    string source = Machine(chain).Replace("public int Count", "public Ctx Next => this; public int Count", StringComparison.Ordinal);
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }
}
