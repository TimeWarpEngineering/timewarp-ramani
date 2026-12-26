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

  public static async Task Flat_Should_RetryAfterFailedStart()
  {
    StepLogMachine stepLogMachine = new();
    Should.Throw<InvalidOperationException>(() => stepLogMachine.Start(new StepLog { FailEntry = true })).Message.ShouldBe("entry failed");
    stepLogMachine.IsStarted.ShouldBeFalse();
    stepLogMachine.MachineConfiguration.ShouldBe(MachineConfiguration.EmptyMachineConfiguration);
    stepLogMachine.Start(new StepLog());
    stepLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["A"]);
    await Task.CompletedTask;
  }

  public static async Task Composite_Should_RetryAfterFailedStart()
  {
    NestLogMachine nestLogMachine = new();
    Should.Throw<InvalidOperationException>(() => nestLogMachine.Start(new NestLog { FailEntry = true })).Message.ShouldBe("entry failed");
    nestLogMachine.IsStarted.ShouldBeFalse();
    nestLogMachine.MachineConfiguration.ShouldBe(MachineConfiguration.EmptyMachineConfiguration);
    nestLogMachine.Start(new NestLog());
    nestLogMachine.MachineConfiguration.ActiveStates.ShouldBe(["Outer", "A", "A1"]);
    await Task.CompletedTask;
  }

  public static async Task Orthogonal_Should_RetryAfterFailedStart()
  {
    OrthoNestMachine orthoNestMachine = new();
    Should.Throw<InvalidOperationException>(() => orthoNestMachine.Start(new OrthoLog { FailEntry = true })).Message.ShouldBe("entry failed");
    orthoNestMachine.IsStarted.ShouldBeFalse();
    orthoNestMachine.MachineConfiguration.ShouldBe(MachineConfiguration.EmptyMachineConfiguration);
    orthoNestMachine.Start(new OrthoLog());
    orthoNestMachine.MachineConfiguration.ActiveStates.ShouldBe(["Top", "L1", "R1"]);
    await Task.CompletedTask;
  }

  private sealed class ThrowingObserver : IMachineStepObserver
  {
    public void OnStep(MachineStep machineStep) => throw new InvalidOperationException("observer failed");
  }

  public static async Task FailedStartObserver_Should_CancelActivityBeforeRetry()
  {
    DoLogMachine doLogMachine = new() { MachineStepObserver = new ThrowingObserver() };
    DoLogCtx doLogCtx = new();
    Should.Throw<InvalidOperationException>(() => doLogMachine.Start(doLogCtx)).Message.ShouldBe("observer failed");
    doLogMachine.IsStarted.ShouldBeFalse();
    ProbeRun probeRun = await doLogCtx.ActivityProbe.RunAsync(0);
    probeRun.CancellationToken.IsCancellationRequested.ShouldBeTrue();
    doLogMachine.MachineStepObserver = null;
    doLogMachine.Start(doLogCtx);
    ProbeRun secondProbeRun = await doLogCtx.ActivityProbe.RunAsync(1);
    secondProbeRun.CancellationToken.IsCancellationRequested.ShouldBeFalse();
    await doLogMachine.SendAsync(new DoLeave());
  }

  public static async Task Submachine_Should_RestoreAfterHostExit()
  {
    HostLogMachine hostLogMachine = new();
    SubCtx subCtx = new();
    hostLogMachine.Start(subCtx);
    hostLogMachine.Send(new SubGo());
    MachineConfiguration beforeMachineConfiguration = hostLogMachine.MachineConfiguration;
    hostLogMachine.MachineStepObserver = new ThrowingObserver();
    Should.Throw<InvalidOperationException>(() => hostLogMachine.Send(new SubStop())).Message.ShouldBe("observer failed");
    subCtx.Log.ShouldContain("entry Other");
    hostLogMachine.MachineStepObserver = null;
    MachineStep ignoredMachineStep = hostLogMachine.Send(new Finish())!;
    ignoredMachineStep.MachineStepOutcome.ShouldBe(MachineStepOutcome.Ignored);
    ignoredMachineStep.MachineConfiguration.ShouldBe(beforeMachineConfiguration);
    HostLogMachine restoredHostLogMachine = new();
    SubCtx restoredSubCtx = new();
    restoredHostLogMachine.Restore(new MachineSnapshot(HostLogMachine.DefinitionHash, ignoredMachineStep.MachineConfiguration), restoredSubCtx);
    hostLogMachine.Send(new SubShared());
    restoredHostLogMachine.Send(new SubShared());
    subCtx.Log.ShouldContain("inner SubShared");
    restoredSubCtx.Log.ShouldContain("inner SubShared");
    await Task.CompletedTask;
  }
}
