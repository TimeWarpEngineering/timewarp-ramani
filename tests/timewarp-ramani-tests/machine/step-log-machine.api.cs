#region Purpose
// Tests for the generated machine API beyond the UML rules: Start/Restore/Send guards, the bound
// context, and what a throwing behavior leaves behind.
#endregion

#region Design
// ThrowingEffect_Should_PropagateAfterExitAndLeaveTheMachineUsable:
// B's exit ran; the effect threw before C was entered, so B is still the active state.
//
// GeneratedMachineName_Should_MatchTheChain:
// This project loads TimeWarp.Ramani.Generators as an analyzer, so the real compiler emitted these
// members from the chains in examples/ and uml-conformance/.
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class MachineApi_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MachineApi_Given_>();

  public static async Task SendBeforeStart_Should_Throw()
  {
    StepLogMachine stepLogMachine = new();

    Should.Throw<InvalidOperationException>(() => stepLogMachine.Send(new Go())).Message.ShouldContain("not started");
    await Task.CompletedTask;
  }

  public static async Task SecondStartOrRestore_Should_Throw()
  {
    StepLogMachine stepLogMachine = new();
    stepLogMachine.Start(new StepLog());

    Should.Throw<InvalidOperationException>(() => stepLogMachine.Start(new StepLog()));
    Should.Throw<InvalidOperationException>(() => stepLogMachine.Restore(Step.B, new StepLog()));
    await Task.CompletedTask;
  }

  public static async Task RestoreToAnUndeclaredState_Should_Throw()
  {
    StepLogMachine stepLogMachine = new();

    Should.Throw<ArgumentOutOfRangeException>(() => stepLogMachine.Restore(Step.NeverDeclared, new StepLog()));
    stepLogMachine.IsStarted.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Restore_Should_RunNoBehavior()
  {
    StepLogMachine stepLogMachine = new();
    StepLog stepLog = new() { StepLogMachine = stepLogMachine };

    stepLogMachine.Restore(Step.B, stepLog);

    stepLogMachine.State.ShouldBe(Step.B);
    stepLog.Entries.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task NullSignal_Should_Throw()
  {
    StepLogMachine stepLogMachine = new();
    stepLogMachine.Start(new StepLog());

    Should.Throw<ArgumentNullException>(() => stepLogMachine.Send(null!));
    await Task.CompletedTask;
  }

  public static async Task ThrowingEffect_Should_PropagateAfterExitAndLeaveTheMachineUsable()
  {
    StepLogMachine stepLogMachine = new();
    StepLog stepLog = new() { StepLogMachine = stepLogMachine };
    stepLogMachine.Restore(Step.B, stepLog);

    Should.Throw<InvalidOperationException>(() => stepLogMachine.Send(new Fail())).Message.ShouldBe("effect failed");

    stepLog.Entries.ShouldBe(["exit B in B"]);
    stepLogMachine.State.ShouldBe(Step.B);
    stepLogMachine.Send(new Go());
    stepLogMachine.State.ShouldBe(Step.C);
    await Task.CompletedTask;
  }

  public static async Task GeneratedMachineName_Should_MatchTheChain()
  {
    TaskPhaseMachine.MachineName.ShouldBe("task-phase");
    TaskPhaseMachine.Definition().Name.ShouldBe(TaskPhaseMachine.MachineName);
    PowerMachine.MachineName.ShouldBe("power");
    await Task.CompletedTask;
  }
}
