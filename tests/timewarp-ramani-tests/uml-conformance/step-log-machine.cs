#region Purpose
// A small flat machine that logs every behavior with the active state, for the UML 2.5.1 clause
// 14.2 run-time conformance tests (uml-conformance/event-processing.cs).
#endregion
#region Design
// Each behavior logs "<what> in <State>", so a test can see the order of exit, effect and entry
// behaviors and which state was active while each ran. StepLog holds the machine so a behavior can
// send a signal during a step (run-to-completion test). C's entry is a static method group
// (StepActions.EnterC) and the other behaviors are lambdas, so both emitted forms run here.
// BaseSignal/DerivedSignal exercise compatible-type matching (14.2.3.9.2).
#endregion

namespace RamaniExamples;

public enum Step
{
  A,
  B,
  C,
  End,
  NeverDeclared,
}

public sealed record Go : ISignal;

public sealed record Again : ISignal;

public sealed record Finish : ISignal;

public sealed record Fail : ISignal;

public record BaseSignal : ISignal;

public sealed record DerivedSignal : BaseSignal;

public sealed class StepLog
{
  public bool FailEntry { get; init; }

  public List<string> Entries { get; } = [];

  public StepLogMachine? StepLogMachine { get; set; }

  public bool SendGoOnEnterB { get; set; }

  public MachineStep? SentFromEntryMachineStep { get; set; }

  public void Add(string what) => Entries.Add($"{what} in {StepLogMachine?.State}");
}

public static class StepActions
{
  public static void EnterC(StepLog stepLog) => stepLog.Add("enter C");
}

public sealed partial class StepLogMachine
{
  public List<string> Unhandled { get; } = [];

  public static StateMachineDefinition Definition() =>
    Machine.Named<Step, StepLog>("step-log")
      .Initial(Step.A)
      .State(Step.A)
        .Entry(static stepLog =>
        {
          stepLog.Add("enter A");
          if (stepLog.FailEntry)
          {
            throw new InvalidOperationException("entry failed");
          }
        })
        .Exit(static stepLog => stepLog.Add("exit A"))
        .On<Go>().GoTo(Step.B).Effect(static (stepLog, _) => stepLog.Add("effect A->B")).Done()
        .On<BaseSignal>().GoTo(Step.C).Done()
        .Done()
      .State(Step.B)
        .Entry(static stepLog =>
        {
          stepLog.Add("enter B");
          if (stepLog.SendGoOnEnterB)
          {
            stepLog.SentFromEntryMachineStep = stepLog.StepLogMachine!.Send(new Go());
          }

          stepLog.Add("enter B done");
        })
        .Exit(static stepLog => stepLog.Add("exit B"))
        .On<Go>().GoTo(Step.C).Done()
        .On<Again>().GoTo(Step.B).Effect(static (stepLog, signalAgain) => stepLog.Add($"effect B->B on {signalAgain.GetType().Name}")).Done()
        .On<Fail>().GoTo(Step.C).Effect(static (_, _) => throw new InvalidOperationException("effect failed")).Done()
        .Done()
      .State(Step.C)
        .Entry(StepActions.EnterC)
        .On<Finish>().GoTo(Step.End).Done()
        .Done()
      .Final(Step.End)
      .Build();

  partial void OnUnhandled(ISignal signal, Step step) => Unhandled.Add($"{signal.GetType().Name} in {step}");
}
