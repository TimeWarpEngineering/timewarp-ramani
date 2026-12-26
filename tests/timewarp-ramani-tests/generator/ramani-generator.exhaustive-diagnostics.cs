#region Purpose
// Generator diagnostics added by task 008 (refusals and pair exhaustiveness): SM027 for an exhaustive
// machine with an undecided pair, SM028 for the same pair without `.Exhaustive()`, the explicit signal
// universe catching a type no state mentions, RefuseOthers satisfying the check (with its SM029 note),
// guarded rows without Else not deciding a pair, SM030 for a dead refusal, the rules Build() enforces
// that SM023 covers, SM012 for a non-constant reason, and the definition hash covering refusals.
// Task 012: the machine-wide RefuseOthers deciding every pair (SM027, SM028), its one SM029 note, SM023
// for a second one, SM031 beside an OnUnhandled hook, and the hash covering it only when present.
#endregion
#region Design
// Same shape as ramani-generator.phase4-diagnostics.cs: each input is the Clean machine with one
// change. Clean is exhaustive and decides every pair of its universe {Go, Stop, Ping}: Idle with rows
// and explicit refusals, Busy with a row and RefuseOthers, inside composite Group whose row on Ping
// decides Ping for its substate Inner. Runs keep SM028 (keepUndecidedPairs), which the driver drops by
// default.
//
// RefusalExample_Should_CompileWithTheSampleDoorMachine:
// Compile the caller straight from the guide against the generated Send method.
//
// ExhaustiveMachine_WhenEveryPairIsDecided_Should_GenerateAndCompile:
// Every pair of the universe is decided, by the state or by a container (Group decides Ping
// for Inner), so the exhaustive machine generates and compiles. The only diagnostic is the SM029 note.
//
// ExhaustiveMachine_WhenAPairIsUndecided_Should_ReportSM027:
// `.Exhaustive()`: a state with no row, deferral or refusal for a universe type (on itself or
// a container) is SM027, an Error, so the machine is not emitted. One diagnostic per state, naming the type.
//
// NonExhaustiveMachine_WhenAPairIsUndecided_Should_WarnSM028AndGenerate:
// Without `.Exhaustive()` the same pair is legal UML (the signal is ignored, 14.2.3.9.1), so it
// is SM028, a Warning, and the machine is still generated.
//
// ExplicitSignalUniverse_Should_CatchASignalNoStateMentions:
// Signal universe: by default it is inferred from On, Defer and Refuse, so Knock (named by no
// state) is not checked. `.Signals<...>()` declares it, and every state that does not decide it is
// reported; Busy's RefuseOthers decides it there.
//
// RefuseOthers_Should_SatisfyTheCheckAndNoteThatItWeakensTheProof:
// RefuseOthers is a default arm. It satisfies the check for its state (Busy names no row for Go
// or Ping and is not reported), and in an exhaustive machine SM029 notes that it weakens the proof.
//
// GuardedRowsWithoutElse_Should_NotDecideAPair:
// A guarded transition with no Else may not be enabled, so it does not decide the pair; an
// Else (or a refusal for the fallback) does.
//
// RefusalBehindAnUnguardedTransition_Should_WarnSM030:
// Dispatch tries a state's transitions before its refusals, so a refusal behind an unguarded
// transition on the same type never takes effect: SM030, a Warning.
//
// IllFormedRefusals_Should_ReportSM023AndSM012:
// What Build() throws on is SM023 here (a type refused twice, refused and deferred, RefuseOthers
// twice), and a reason that is not a compile-time constant is SM012.
//
// DefinitionHash_Should_CoverRefusalsButNotTheExhaustivenessOptIn:
// Refusals change dispatch, so the definition hash covers them; `.Exhaustive()` and
// `.Signals<...>()` are compile-time checks only and leave the hash as it was.
//
// MachineWide:
// Clean with no per-state refusal at all, decided only by a machine-wide RefuseOthers.
//
// MachineWideRefuseOthers_Should_DecideEveryPairAndNoteSM029Once:
// A machine-wide RefuseOthers decides every pair of every state, so an exhaustive machine with
// no per-state refusal compiles (no SM027) and the same machine without `.Exhaustive()` has no SM028.
// SM029 notes it once, and says the proof is the fallback, not per-state decisions.
//
// MachineWideRefuseOthers_Twice_Should_ReportSM023:
// A second machine-wide RefuseOthers throws at run time, so the generator reports SM023.
//
// MachineWideRefuseOthers_BesideOnUnhandled_Should_WarnSM031:
// With a machine-wide RefuseOthers no signal is ignored, so an implemented OnUnhandled is dead.
// SM031 (a Warning) names both, at the hook; the machine still generates. Without the hook, no SM031.
//
// DefinitionHash_Should_CoverTheMachineWideRefuseOthersOnlyWhenPresent:
// The machine-wide factory changes dispatch, so the hash covers it (its body too); a machine
// without it writes nothing for it, so its hash is the one it had before (the snapshot tests pin those).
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

  public static async Task RefusalExample_Should_CompileWithTheSampleDoorMachine()
  {
    string root = RamaniGeneratorDriver.FindRepoRoot();
    string guide = await File.ReadAllTextAsync(Path.Combine(root, "documentation/refusals-and-exhaustiveness.md"));
    string section = guide.ReplaceLineEndings("\n").Split("## The caller reads the step")[1].Split("\n## ")[0];
    string example = section.Split("```csharp\n")[1].Split("\n```")[0];
    example.ShouldContain("machine.Send(new CloseDoor())");

    string door = await File.ReadAllTextAsync(Path.Combine(root, "samples/ramani-aot-host/door-machine.cs"));
    string source = $$"""
      using System.Collections.Generic;
      using TimeWarp.Ramani;
      {{door}}
      public static class Caller
      {
        public static void Close(DoorMachine machine, System.IO.TextWriter log)
        {
          {{example}}
        }
      }
      """;
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
  }

  public static async Task ExhaustiveMachine_WhenEveryPairIsDecided_Should_GenerateAndCompile()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(Clean);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["SM029"]);
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    await Task.CompletedTask;
  }

  public static async Task ExhaustiveMachine_WhenAPairIsUndecided_Should_ReportSM027()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(With(".Refuse<Stop>(\"not running\")", string.Empty));

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static candidateDiagnostic => candidateDiagnostic.Id == "SM027");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    Message(diagnostic).ShouldContain("state 'Idle' does not decide Stop");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NonExhaustiveMachine_WhenAPairIsUndecided_Should_WarnSM028AndGenerate()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(With(".Exhaustive()", string.Empty).Replace(".Refuse<Stop>(\"not running\")", string.Empty, StringComparison.Ordinal));

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    diagnostic.Id.ShouldBe("SM028");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' does not decide Stop");
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task ExplicitSignalUniverse_Should_CatchASignalNoStateMentions()
  {
    RamaniGeneratorRun inferredRamaniGeneratorRun = Run(Clean);
    inferredRamaniGeneratorRun.GeneratorDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "SM027");

    RamaniGeneratorRun declaredRamaniGeneratorRun = Run(With(".Exhaustive()", ".Exhaustive().Signals<Go, Stop, Ping, Knock>()"));

    string[] messages = declaredRamaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM027").Select(Message).ToArray();
    messages.Length.ShouldBe(2);
    messages.ShouldContain(static m => m.Contains("state 'Idle' does not decide Knock", StringComparison.Ordinal));
    messages.ShouldContain(static m => m.Contains("state 'Inner' does not decide Knock", StringComparison.Ordinal));
    messages.ShouldNotContain(static m => m.Contains("'Busy'", StringComparison.Ordinal));
    declaredRamaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task RefuseOthers_Should_SatisfyTheCheckAndNoteThatItWeakensTheProof()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(Clean);

    Diagnostic noteDiagnostic = ramaniGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    noteDiagnostic.Id.ShouldBe("SM029");
    noteDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Info);
    Message(noteDiagnostic).ShouldContain("RefuseOthers on state 'Busy'");

    RamaniGeneratorRun withoutRamaniGeneratorRun = Run(With(".RefuseOthers(static (_, signal) => \"busy\")", string.Empty));
    withoutRamaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM027").Select(Message).ShouldHaveSingleItem().ShouldContain("state 'Busy' does not decide Go, Ping");
    await Task.CompletedTask;
  }

  public static async Task GuardedRowsWithoutElse_Should_NotDecideAPair()
  {
    string guarded = With(".On<Go>().GoTo(S.Busy).Done()", ".On<Go>().When(static (ctx, _) => ctx.IsOpen).GoTo(S.Busy).Done()");
    Run(guarded).GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM027").Select(Message).ShouldHaveSingleItem().ShouldContain("state 'Idle' does not decide Go");

    string withElse = guarded.Replace("ctx.IsOpen).GoTo(S.Busy).Done()", "ctx.IsOpen).GoTo(S.Busy).Done().On<Go>().Else().Internal().Done()", StringComparison.Ordinal);
    Run(withElse).GeneratorDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "SM027");
    await Task.CompletedTask;
  }

  public static async Task RefusalBehindAnUnguardedTransition_Should_WarnSM030()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(\"idle\").Refuse<Go>(\"dead\")"));

    Diagnostic diagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static candidateDiagnostic => candidateDiagnostic.Id == "SM030");
    diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(diagnostic).ShouldContain("state 'Idle' refuses Go but handles Go with an unguarded transition");
    await Task.CompletedTask;
  }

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
      RamaniGeneratorRun ramaniGeneratorRun = Run(chain);
      ramaniGeneratorRun.GeneratorDiagnosticIds.ShouldContain("SM023", chain);
      ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    }

    RamaniGeneratorRun nonConstantRamaniGeneratorRun = Run(With(".Refuse<Ping>(\"idle\")", ".Refuse<Ping>(string.Concat(\"i\", \"dle\"))"));
    nonConstantRamaniGeneratorRun.GeneratorDiagnosticIds.ShouldContain("SM012");
    await Task.CompletedTask;
  }

  public static async Task DefinitionHash_Should_CoverRefusalsButNotTheExhaustivenessOptIn()
  {
    string clean = HashOf(Clean);

    HashOf(With("\"not running\"", "\"stopped\"")).ShouldNotBe(clean);
    HashOf(With("(_, signal) => \"busy\"", "(_, signal) => \"occupied\"")).ShouldNotBe(clean);
    HashOf(With(".Exhaustive()", string.Empty)).ShouldBe(clean);
    HashOf(With(".Exhaustive()", ".Exhaustive().Signals<Go>()")).ShouldBe(clean);
    await Task.CompletedTask;
  }

  private const string MachineWide = """
    Machine.Named<S, Ctx>("m")
          .Exhaustive()
          .RefuseOthers(static (_, state, signal) => $"{signal.GetType().Name} in {state}")
          .Initial(S.Idle)
          .State(S.Idle, i => i
            .On<Go>().GoTo(S.Busy).Done())
          .State(S.Busy, b => b
            .On<Stop>().GoTo(S.Group).Done())
          .State(S.Group, g => g
            .Initial(S.Inner)
            .On<Ping>().GoTo(S.End).Done()
            .State(S.Inner, n => n
              .On<Go>().GoTo(S.Idle).Done()))
          .Final(S.End)
          .Build();
    """;

  public static async Task MachineWideRefuseOthers_Should_DecideEveryPairAndNoteSM029Once()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(MachineWide);

    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    Diagnostic noteDiagnostic = ramaniGeneratorRun.GeneratorDiagnostics.ShouldHaveSingleItem();
    noteDiagnostic.Id.ShouldBe("SM029");
    noteDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Info);
    Message(noteDiagnostic).ShouldContain("RefuseOthers on the machine (machine-wide)");
    Message(noteDiagnostic).ShouldContain("satisfied for every state by this machine-wide fallback, not by per-state decisions");
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();

    RamaniGeneratorRun withoutProofRamaniGeneratorRun = Run(MachineWide.Replace(".Exhaustive()", string.Empty, StringComparison.Ordinal));
    withoutProofRamaniGeneratorRun.GeneratorDiagnostics.ShouldBeEmpty();

    RamaniGeneratorRun declaredRamaniGeneratorRun = Run(MachineWide.Replace(".Exhaustive()", ".Exhaustive().Signals<Go, Stop, Ping, Knock>()", StringComparison.Ordinal));
    declaredRamaniGeneratorRun.GeneratorDiagnosticIds.ShouldBe(["SM029"]);

    RamaniGeneratorRun withoutRamaniGeneratorRun = Run(MachineWide.Replace(".RefuseOthers(static (_, state, signal) => $\"{signal.GetType().Name} in {state}\")", string.Empty, StringComparison.Ordinal));
    withoutRamaniGeneratorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "SM027").Select(Message).ShouldContain(static m => m.Contains("state 'Idle' does not decide Stop, Ping", StringComparison.Ordinal));
    await Task.CompletedTask;
  }

  public static async Task MachineWideRefuseOthers_Twice_Should_ReportSM023()
  {
    RamaniGeneratorRun ramaniGeneratorRun = Run(MachineWide.Replace(".Exhaustive()", ".Exhaustive().RefuseOthers(static (_, _, _) => \"again\")", StringComparison.Ordinal));

    Message(ramaniGeneratorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "SM023")).ShouldContain("already declares a machine-wide RefuseOthers");
    ramaniGeneratorRun.GeneratedSources.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task MachineWideRefuseOthers_BesideOnUnhandled_Should_WarnSM031()
  {
    string source = Machine(MachineWide).Replace
    (
      "public static StateMachineDefinition Definition() =>",
      "partial void OnUnhandled(ISignal signal, S s) { }\n  public static StateMachineDefinition Definition() =>",
      StringComparison.Ordinal
    );
    source.ShouldContain("partial void OnUnhandled");
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source, keepUndecidedPairs: true);

    Diagnostic warningDiagnostic = ramaniGeneratorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "SM031");
    warningDiagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
    Message(warningDiagnostic).ShouldContain("machine-wide RefuseOthers");
    Message(warningDiagnostic).ShouldContain("OnUnhandled hook on 'M' can never run");
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    ramaniGeneratorRun.GeneratedSources.ShouldHaveSingleItem();

    Run(MachineWide).GeneratorDiagnosticIds.ShouldNotContain("SM031");
    await Task.CompletedTask;
  }

  public static async Task DefinitionHash_Should_CoverTheMachineWideRefuseOthersOnlyWhenPresent()
  {
    string machineWide = HashOf(MachineWide);
    string without = HashOf
    (
      MachineWide
        .Replace(".RefuseOthers(static (_, state, signal) => $\"{signal.GetType().Name} in {state}\")", string.Empty, StringComparison.Ordinal)
        .Replace(".Exhaustive()", string.Empty, StringComparison.Ordinal)
    );

    machineWide.ShouldNotBe(without);
    HashOf(MachineWide.Replace("} in {state}", "} at {state}", StringComparison.Ordinal)).ShouldNotBe(machineWide);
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
