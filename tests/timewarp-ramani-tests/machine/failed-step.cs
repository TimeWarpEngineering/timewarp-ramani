#region Purpose
// A step that throws must leave a configuration the next ignored step can report and restore.
#endregion
#region Design
// The composite exit writes history. The second orthogonal region fails after the first
// has already changed. The activity exit cancels its token before the failing effect.
#endregion

namespace RamaniExamples;

[TestTag("Machine")]
public class FailedStep_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<FailedStep_Given_>();

  public static async Task Flat_Should_RestoreAfterFailedEffect()
  {
    StepLogMachine stepLogMachine = new();
    stepLogMachine.Restore(Step.B, new StepLog { StepLogMachine = stepLogMachine });
    MachineConfiguration beforeMachineConfiguration = stepLogMachine.MachineConfiguration;
    Should.Throw<InvalidOperationException>(() => stepLogMachine.Send(new Fail())).Message.ShouldBe("effect failed");
    MachineStep ignoredMachineStep = stepLogMachine.Send(new Finish())!;
    ignoredMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    StepLogMachine restoredStepLogMachine = new();
    restoredStepLogMachine.Restore(new MachineSnapshot(StepLogMachine.DefinitionHash, ignoredMachineStep.MachineConfiguration), new StepLog());
    restoredStepLogMachine.MachineConfiguration.ShouldBe(beforeMachineConfiguration);
    await Task.CompletedTask;
  }

  public static async Task Composite_Should_RestoreLeafAndHistory()
  {
    NestLogMachine nestLogMachine = new();
    nestLogMachine.Start(new NestLog());
    MachineConfiguration beforeMachineConfiguration = nestLogMachine.MachineConfiguration;
    Should.Throw<InvalidOperationException>(() => nestLogMachine.Send(new Fail())).Message.ShouldBe("after history");
    MachineStep ignoredMachineStep = nestLogMachine.Send(new Finish())!;
    ignoredMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    NestLogMachine restoredNestLogMachine = new();
    restoredNestLogMachine.Restore(new MachineSnapshot(NestLogMachine.DefinitionHash, ignoredMachineStep.MachineConfiguration), new NestLog());
    restoredNestLogMachine.MachineConfiguration.ShouldBe(beforeMachineConfiguration);
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_Should_RestoreEveryRegion()
  {
    OrthoLogMachine orthoLogMachine = new();
    orthoLogMachine.Start(new OrthoLog());
    orthoLogMachine.Send(new OrthoGo());
    MachineConfiguration beforeMachineConfiguration = orthoLogMachine.MachineConfiguration;
    Should.Throw<InvalidOperationException>(() => orthoLogMachine.Send(new Fail())).Message.ShouldBe("second region");
    MachineStep ignoredMachineStep = orthoLogMachine.Send(new Finish())!;
    ignoredMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    OrthoLogMachine restoredOrthoLogMachine = new();
    restoredOrthoLogMachine.Restore(new MachineSnapshot(OrthoLogMachine.DefinitionHash, ignoredMachineStep.MachineConfiguration), new OrthoLog());
    restoredOrthoLogMachine.MachineConfiguration.ShouldBe(beforeMachineConfiguration);
    await Task.CompletedTask;
  }

  public static async Task FailedExit_Should_RestartCancelledActivityWithoutRepeatingEntry()
  {
    DoLogMachine doLogMachine = new();
    DoLogCtx doLogCtx = new();
    doLogMachine.Start(doLogCtx);
    ProbeRun firstProbeRun = await doLogCtx.ActivityProbe.RunAsync(0);
    await Should.ThrowAsync<InvalidOperationException>(() => doLogMachine.SendAsync(new Fail()));
    ProbeRun secondProbeRun = await doLogCtx.ActivityProbe.RunAsync(1);
    firstProbeRun.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    secondProbeRun.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    secondProbeRun.LogAtStart.ShouldBe(["entry Working", "exit Working"]);
    await doLogMachine.SendAsync(new DoLeave());
  }
}
