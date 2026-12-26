#region Purpose
// Generator diagnostics and emission for task 034: `.Refuse<T>(Func<TContext, string>)` reports SM023,
// SM030 and SM012 as the constant overload does, decides pairs for `.Exhaustive()` with no SM029, is
// hashed only when present, and SignalsEffectiveIn is a delegation on a flat machine.
#endregion
#region Design
// Same shape as ramani-generator.exhaustive-diagnostics.cs: each input is the Clean machine with one
// change. Clean is exhaustive and decides every pair of {Go, Stop, Ping} with transitions and dynamic
// refusals only (no RefuseOthers), so its only expected diagnostic set is empty. Runs keep SM028.
//
// ExhaustiveMachine_DecidedByDynamicRefusals_Should_GenerateWithNoDiagnostic:
// Dynamic refusals are explicit per-signal decisions, so an exhaustive machine decided by them
// generates and compiles with no SM027 and no SM029 (that note is for RefuseOthers only).
//
// RemovingADynamicRefusal_Should_LeaveThePairUndecided:
// Removing a dynamic refusal leaves the pair undecided (SM027), and without `.Exhaustive()`
// the same pair is SM028, as for the constant overload.
//
// DynamicRefusalBehindAnUnguardedTransition_Should_WarnSM030:
// A dynamic refusal behind an unguarded transition on the same type never takes effect: SM030.
//
// IllFormedDynamicRefusals_Should_ReportSM023AndSM012:
// What Build() throws on is SM023 (a type refused twice in either form, refused and deferred),
// and a factory that captures or is an instance member is SM012, the behavior rule.
//
// DefinitionHash_Should_CoverTheDynamicRefusalFactory:
// A dynamic refusal changes dispatch, so the hash covers its factory (body included), and it
// differs from the constant form; a machine with constant refusals only keeps its hash (the snapshot
// tests pin those).
//
// SignalsEffectiveIn_Should_DelegateOnAFlatMachineAndPrecomputeOnAHierarchy:
// A flat machine emits SignalsEffectiveIn as a call to SignalsHandledIn and no extra arrays;
// a hierarchical one emits one array per state that has an effective signal.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class DynamicRefusalDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DynamicRefusalDiagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Idle, Busy, Group, Inner, End }
    public sealed record Go : ISignal;
    public sealed record Stop : ISignal;
    public sealed record Ping : ISignal;
    public sealed class Ctx { public M Machine { get; set; } = null!; public bool IsOpen { get; set; } public string Id { get; set; } = "1"; }

    public sealed partial class M
    {
      public static StateMachineDefinition Definition() =>
        {{chain}}

      private static string BusyReason(Ctx ctx) => $"busy {ctx.Id}";
    }
    """;

  private const string Clean = """
    Machine.Named<S, Ctx>("m")
          .Exhaustive()
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .On<Go>().GoTo(S.Busy).Done()
            .Refuse<Stop>(static ctx => $"task {ctx.Id} is not running")
            .Refuse<Ping>("idle"))
          .State(S.Busy, b => b
            .On<Stop>().GoTo(S.Group).Done()
            .Refuse<Go>(BusyReason)
            .Refuse<Ping>(static ctx => "busy ping"))
          .State(S.Group, g => g
            .Initial(S.Inner)
            .On<Ping>().GoTo(S.End).Done()
            .State(S.Inner, n => n
              .On<Go>().GoTo(S.Idle).Done()
              .Refuse<Stop>(static ctx => "inner")))
          .Final(S.End)
          .Build();
    """;

  private static string Message(Diagnostic diagnostic) => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

  private static string With(string from, string to)
  {
    Clean.ShouldContain(from);
    return Clean.Replace(from, to, StringComparison.Ordinal);
  }

  private static RamaniGeneratorRun Run(string chain) => RamaniGeneratorDriver.Run(Machine(chain), keepUndecidedPairs: true);

  public static async Task ExhaustiveMachine_DecidedByDynamicRefusals_Should_GenerateWithNoDiagnostic()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(Clean);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string generated = ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    generated.ShouldContain("BusyReason(MachineContext)");
    await Task.CompletedTask;
  }

  public static async Task RefusalFactoryReadingGeneratedState_Should_GenerateAndCompile()
  {
    const string Chain = """
      Machine.Named<S, Ctx>("m")
            .Initial(S.Idle)
            .State(S.Idle)
              .On<Go>().GoTo(S.Idle).Done()
              .Refuse<Stop>(static ctx => $"not in {ctx.Machine.State}")
              .Done()
            .Build();
      """;
    RamaniGeneratorRun ramaniGeneratorRun = Run(Chain);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem().SourceText.ToString().ShouldContain("ctx.Machine.State");
    await Task.CompletedTask;
  }

  public static async Task RemovingADynamicRefusal_Should_LeaveThePairUndecided()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(With(".Refuse<Stop>(static ctx => $\"task {ctx.Id} is not running\")", string.Empty));
    Message(ramaniGeneratorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "SM027")).ShouldContain("state 'Idle' does not decide Stop");

    RamaniGeneratorRun warnRamaniGeneratorRun = Run(With(".Exhaustive()", string.Empty).Replace(".Refuse<Stop>(static ctx => $\"task {ctx.Id} is not running\")", string.Empty, StringComparison.Ordinal));
    Message(warnRamaniGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem()).ShouldContain("state 'Idle' does not decide Stop");
    await Task.CompletedTask;
  }

  public static async Task DynamicRefusalBehindAnUnguardedTransition_Should_WarnSM030()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Go>(static ctx => \"dead\")"));

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static candidateDiagnostic => candidateDiagnostic.Id == "SM030");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' refuses Go but handles Go with an unguarded transition");
    await Task.CompletedTask;
  }

  public static async Task IllFormedDynamicRefusals_Should_ReportSM023AndSM012()
  {
    string[] sm023 =
    [
      With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Ping>(static ctx => \"again\")"),
      With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Stop>(static ctx => \"again\")"),
      With(".Refuse<Ping>(\"idle\")", ".Defer<Ping>().Refuse<Ping>(static ctx => \"idle\")"),
      With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(static ctx => \"idle\").Defer<Ping>()"),
    ];
    foreach (string chain in sm023)
    {
      RamaniGeneratorRun ramaniGeneratorRun = Run(chain);
      ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldContain("SM023", chain);
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    string capturing = Machine(Clean).Replace
    (
      "public static StateMachineDefinition Definition() =>",
      "private string Suffix = \"!\";\n  public static StateMachineDefinition Definition() =>",
      StringComparison.Ordinal
    ).Replace("static ctx => \"inner\"", "ctx => \"inner\" + Suffix", StringComparison.Ordinal);
    capturing.ShouldContain("+ Suffix");
    RamaniGeneratorDriver.Run(capturing, keepUndecidedPairs: true).GeneratorDiagnosticIds.ShouldContain("SM012");
    await Task.CompletedTask;
  }

  public static async Task DefinitionHash_Should_CoverTheDynamicRefusalFactory()
  {
    string clean = HashOf(Clean);

    HashOf(With("static ctx => \"inner\"", "static ctx => \"inner!\"")).ShouldNotBe(clean);
    HashOf(With("static ctx => \"inner\"", "\"inner\"")).ShouldNotBe(clean);
    HashOf(With(".Exhaustive()", string.Empty)).ShouldBe(clean);
    await Task.CompletedTask;
  }

  public static async Task SignalsEffectiveIn_Should_DelegateOnAFlatMachineAndPrecomputeOnAHierarchy()
  {
    const string Flat = """
      Machine.Named<S, Ctx>("flat")
            .Initial(S.Idle)
            .State(S.Idle, i => i.On<Go>().GoTo(S.Busy).Done())
            .State(S.Busy, b => b.On<Stop>().GoTo(S.Idle).Done())
            .Build();
      """;
    string flat = Run(Flat).GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    flat.ShouldContain("SignalsEffectiveIn(global::Demo.S state) => SignalsHandledIn(state);");
    flat.ShouldNotContain("EffectiveSignals");

    string nested = Run(Clean).GeneratedSources.ShouldHaveSingleItem().SourceText.ToString();
    nested.ShouldContain("InnerEffectiveSignals = new global::System.Type[] { typeof(global::Demo.Go), typeof(global::Demo.Ping) };");
    await Task.CompletedTask;
  }

  private static string HashOf(string chain)
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(chain);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    return ramaniGeneratorRun.Constant("Demo.M", "DefinitionHash");
  }
}
