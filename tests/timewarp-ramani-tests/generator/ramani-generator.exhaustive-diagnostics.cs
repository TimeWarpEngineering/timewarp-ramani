#region Purpose
// Generator diagnostics added by task 008 (refusals and pair exhaustiveness): SM027 for an exhaustive
// machine with an undecided pair, SM028 for the same pair without `.Exhaustive()`, the explicit signal
// universe catching a type no state mentions, RefuseOthers satisfying the check (with its SM029 note),
// guarded rows without Else not deciding a pair, SM030 for a dead refusal, the rules Build() enforces
// that SM023 covers, SM012 for a non-constant reason, and the definition hash covering refusals.
#endregion
#region Design
// Same shape as ramani-generator.phase4-diagnostics.cs: each input is the Clean machine with one
// change. Clean is exhaustive and decides every pair of its universe {Go, Stop, Ping}: Idle with rows
// and explicit refusals, Busy with a row and RefuseOthers, inside composite Group whose row on Ping
// decides Ping for its substate Inner. Runs keep SM028 (keepUndecidedPairs), which the driver drops by
// default.
#endregion

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class ExhaustiveDiagnostics_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExhaustiveDiagnostics_Given_>();

  private static string Machine(string chain) => $$"""
    using TimeWarp.Ramani;

    namespace Demo;

    public enum S { Idle, Busy, Group, Inner, End }
    public sealed record Go : ISignal;
    public sealed record Stop : ISignal;
    public sealed record Ping : ISignal;
    public sealed record Knock : ISignal;
    public sealed class Ctx { public bool IsOpen { get; set; } }

    public sealed partial class M
    {
      public static StateMachineDefinition Definition() =>
        {{chain}}
    }
    """;

  private const string Clean = """
    Machine.Named<S, Ctx>("m")
          .Exhaustive()
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .On<Go>().GoTo(S.Busy).Done()
            .Refuse<Stop>("not running")
            .Refuse<Ping>("idle"))
          .State(S.Busy, b => b
            .On<Stop>().GoTo(S.Group).Done()
            .RefuseOthers(static (_, signal) => "busy"))
          .State(S.Group, g => g
            .Initial(S.Inner)
            .On<Ping>().GoTo(S.End).Done()
            .State(S.Inner, n => n
              .On<Go>().GoTo(S.Idle).Done()
              .Refuse<Stop>("inner")))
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

  // Task 008: every pair of the universe is decided, by the state or by a container (Group decides Ping
  // for Inner), so the exhaustive machine generates and compiles. The only diagnostic is the SM029 note.
  public static async Task ExhaustiveMachine_WhenEveryPairIsDecided_Should_GenerateAndCompile()
  {
    RamaniGeneratorRun run = Run(Clean);

    run.Exception.ShouldBeNull();
    run.GeneratorDiagnosticIds.ShouldBe(["SM029"]);
    run.Errors.ShouldBeEmpty();
    run.GeneratedSources.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  // Task 008, `.Exhaustive()`: a state with no row, deferral or refusal for a universe type (on itself or
  // a container) is SM027, an Error, so the machine is not emitted. One diagnostic per state, naming the type.
  public static async Task ExhaustiveMachine_WhenAPairIsUndecided_Should_ReportSM027()
  {
    RamaniGeneratorRun run = Run(With(".Refuse<Stop>(\"not running\")", string.Empty));

    Diagnostic diagnostic = run.GeneratorDiagnostics.Single(static d => d.Id == "SM027");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("state 'Idle' does not decide Stop");
    run.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // Task 008: without `.Exhaustive()` the same pair is legal UML (the signal is ignored, 14.2.3.9.1), so it
  // is SM028, a Warning, and the machine is still generated.
  public static async Task NonExhaustiveMachine_WhenAPairIsUndecided_Should_WarnSM028AndGenerate()
  {
    RamaniGeneratorRun run = Run(With(".Exhaustive()", string.Empty).Replace(".Refuse<Stop>(\"not running\")", string.Empty, StringComparison.Ordinal));

    Diagnostic diagnostic = run.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("SM028");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' does not decide Stop");
    run.GeneratedSources.ShouldHaveSingleItem();
    run.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // Task 008, signal universe: by default it is inferred from On, Defer and Refuse, so Knock (named by no
  // state) is not checked. `.Signals<...>()` declares it, and every state that does not decide it is
  // reported; Busy's RefuseOthers decides it there.
  public static async Task ExplicitSignalUniverse_Should_CatchASignalNoStateMentions()
  {
    RamaniGeneratorRun inferred = Run(Clean);
    inferred.GeneratorDiagnostics.ShouldNotContain(static d => d.Id == "SM027");

    RamaniGeneratorRun declared = Run(With(".Exhaustive()", ".Exhaustive().Signals<Go, Stop, Ping, Knock>()"));

    string[] messages = declared.GeneratorDiagnostics.Where(static d => d.Id == "SM027").Select(Message).ToArray();
    messages.Length.ShouldBe(2);
    messages.ShouldContain(static m => m.Contains("state 'Idle' does not decide Knock", StringComparison.Ordinal));
    messages.ShouldContain(static m => m.Contains("state 'Inner' does not decide Knock", StringComparison.Ordinal));
    messages.ShouldNotContain(static m => m.Contains("'Busy'", StringComparison.Ordinal));
    declared.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  // Task 008: RefuseOthers is a default arm. It satisfies the check for its state (Busy names no row for Go
  // or Ping and is not reported), and in an exhaustive machine SM029 notes that it weakens the proof.
  public static async Task RefuseOthers_Should_SatisfyTheCheckAndNoteThatItWeakensTheProof()
  {
    RamaniGeneratorRun run = Run(Clean);

    Diagnostic note = run.GeneratorDiagnostics.ShouldHaveSingleItem();
    note.Id.ShouldBe("SM029");
    note.Severity.ShouldBe(DiagnosticSeverity.Info);
    Message(note).ShouldContain("RefuseOthers on state 'Busy'");

    RamaniGeneratorRun without = Run(With(".RefuseOthers(static (_, signal) => \"busy\")", string.Empty));
    without.GeneratorDiagnostics.Where(static d => d.Id == "SM027").Select(Message).ShouldHaveSingleItem().ShouldContain("state 'Busy' does not decide Go, Ping");
    await Task.CompletedTask;
  }

  // Task 008: a guarded transition with no Else may not be enabled, so it does not decide the pair; an
  // Else (or a refusal for the fallback) does.
  public static async Task GuardedRowsWithoutElse_Should_NotDecideAPair()
  {
    string guarded = With(".On<Go>().GoTo(S.Busy).Done()", ".On<Go>().When(static (ctx, _) => ctx.IsOpen).GoTo(S.Busy).Done()");
    Run(guarded).GeneratorDiagnostics.Where(static d => d.Id == "SM027").Select(Message).ShouldHaveSingleItem().ShouldContain("state 'Idle' does not decide Go");

    string withElse = guarded.Replace("ctx.IsOpen).GoTo(S.Busy).Done()", "ctx.IsOpen).GoTo(S.Busy).Done().On<Go>().Else().Internal().Done()", StringComparison.Ordinal);
    Run(withElse).GeneratorDiagnostics.ShouldNotContain(static d => d.Id == "SM027");
    await Task.CompletedTask;
  }

  // Task 008: dispatch tries a state's transitions before its refusals, so a refusal behind an unguarded
  // transition on the same type never takes effect: SM030, a Warning.
  public static async Task RefusalBehindAnUnguardedTransition_Should_WarnSM030()
  {
    RamaniGeneratorRun run = Run(With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Go>(\"dead\")"));

    Diagnostic diagnostic = run.GeneratorDiagnostics.Single(static d => d.Id == "SM030");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' refuses Go but handles Go with an unguarded transition");
    await Task.CompletedTask;
  }

  // Task 008: what Build() throws on is SM023 here (a type refused twice, refused and deferred, RefuseOthers
  // twice), and a reason that is not a compile-time constant is SM012.
  public static async Task IllFormedRefusals_Should_ReportSM023AndSM012()
  {
    string[] sm023 =
    [
      With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Ping>(\"again\")"),
      With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Defer<Ping>()"),
      With(".Refuse<Ping>(\"idle\")", ".Defer<Knock>().Refuse<Knock>(\"x\").Refuse<Ping>(\"idle\")"),
      With(".RefuseOthers(static (_, signal) => \"busy\")", ".RefuseOthers(static (_, signal) => \"busy\").RefuseOthers(static (_, _) => \"again\")"),
    ];
    foreach (string chain in sm023)
    {
      RamaniGeneratorRun run = Run(chain);
      run.GeneratorDiagnosticIds.ShouldContain("SM023", chain);
      run.GeneratedSources.ShouldBeEmpty();
    }

    RamaniGeneratorRun nonConstant = Run(With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(string.Concat(\"i\", \"dle\"))"));
    nonConstant.GeneratorDiagnosticIds.ShouldContain("SM012");
    await Task.CompletedTask;
  }

  // Task 008: refusals change dispatch, so the definition hash covers them; `.Exhaustive()` and
  // `.Signals<...>()` are compile-time checks only and leave the hash as it was.
  public static async Task DefinitionHash_Should_CoverRefusalsButNotTheExhaustivenessOptIn()
  {
    string clean = HashOf(Clean);

    HashOf(With("\"not running\"", "\"stopped\"")).ShouldNotBe(clean);
    HashOf(With("(_, signal) => \"busy\"", "(_, signal) => \"occupied\"")).ShouldNotBe(clean);
    HashOf(With(".Exhaustive()", string.Empty)).ShouldBe(clean);
    HashOf(With(".Exhaustive()", ".Exhaustive().Signals<Go>()")).ShouldBe(clean);
    await Task.CompletedTask;
  }

  private static string HashOf(string chain)
  {
    RamaniGeneratorRun run = Run(chain);
    run.Exception.ShouldBeNull();
    run.Errors.ShouldBeEmpty();
    return run.Constant("Demo.M", "DefinitionHash");
  }
}
