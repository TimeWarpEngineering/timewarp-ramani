#region Purpose
// Trace coverage on small machines, including guarded rows with identical destinations.
#endregion
#region Design
// OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder:
// Review round 1, M2: both regions refuse SrPing; the runtime answers with region a's (configuration
// order), so that refusal is the exercised one even though region b's is deeper.
//
// Observe_AfterRestore_Should_StartFromTheRestoredConfiguration:
// Restore reports no step, so attaching after it takes the restored configuration as "before".
#endregion

using RamaniExamples;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class TraceCoverage_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TraceCoverage_Given_>();

  private sealed class Recorder : IMachineStepObserver
  {
    public List<MachineStep> Steps { get; } = [];

    public void OnStep(MachineStep machineStep) => Steps.Add(machineStep);
  }

  public static async Task PartialTrace_Should_ListUnexercisedTransitionsAndIgnoredSteps()
  {
    TraceCoverage traceCoverage = new(GateLogMachine.Definition());
    GateLogMachine gateLogMachine = new();
    traceCoverage.Observe(gateLogMachine);
    gateLogMachine.Start(new RefusalLog());

    gateLogMachine.Send(new GateStop());
    gateLogMachine.Send(new GatePoke());
    gateLogMachine.Send(new GatePing());
    gateLogMachine.Send(new GateGo());
    gateLogMachine.Send(new GatePing());

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverageReport.StepCount.ShouldBe(6);
    traceCoverageReport.DeclaredTransitionCount.ShouldBe(3);
    traceCoverageReport.DeclaredRefusalCount.ShouldBe(3);
    traceCoverageReport.Lines.ShouldBe
    ([
      "transition not exercised: Idle --GatePoke [guard]--> (internal)",
      "transition not exercised: Busy --GateStop--> Idle",
      "step matches no declaration: Idle + GatePing: ignored",
    ]);
    traceCoverageReport.UnexercisedRefusals.ShouldBeEmpty();
    traceCoverageReport.IsComplete.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task FullTrace_Should_BeComplete()
  {
    TraceCoverage traceCoverage = new(GateLogMachine.Definition());
    GateLogMachine gateLogMachine = new();
    traceCoverage.Observe(gateLogMachine);
    RefusalLog refusalLog = new();
    gateLogMachine.Start(refusalLog);

    gateLogMachine.Send(new GateStop());
    gateLogMachine.Send(new GatePoke());
    refusalLog.AllowPoke = true;
    gateLogMachine.Send(new GatePoke());
    gateLogMachine.Send(new GateGo());
    gateLogMachine.Send(new GatePing());
    gateLogMachine.Send(new GateStop());

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverageReport.Lines.ShouldBeEmpty();
    traceCoverageReport.IsComplete.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Refusals_Should_BeCountedPerDeclaration()
  {
    TraceCoverage traceCoverage = new(GateLogMachine.Definition());
    GateLogMachine gateLogMachine = new();
    traceCoverage.Observe(gateLogMachine);
    gateLogMachine.Start(new RefusalLog());

    gateLogMachine.Send(new GateStop());

    traceCoverage.DeclaredRefusals.Select(static declaredRefusal => declaredRefusal.ToString()).ShouldBe(["Idle: GateStop / refuse", "Idle: GatePoke / refuse", "Busy: others / refuse"]);
    traceCoverage.Report().UnexercisedRefusals.Select(static declaredRefusal => declaredRefusal.ToString()).ShouldBe(["Idle: GatePoke / refuse", "Busy: others / refuse"]);
    new DeclaredRefusal(State: null, SignalType: null).ToString().ShouldBe("machine: others / refuse");
    await Task.CompletedTask;
  }

  public static async Task GuardedSubstateRow_Should_NotHideItsContainersRow()
  {
    TraceCoverage traceCoverage = new(GuardFallMachine.Definition());
    GuardFallMachine guardFallMachine = new();
    traceCoverage.Observe(guardFallMachine);
    guardFallMachine.Start(new GuardFallContext { InnerAllowed = false });

    guardFallMachine.Send(new GfGo());
    guardFallMachine.MachineConfiguration.ActiveStates.ShouldBe(["Away"]);

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverageReport.UnexercisedTransitions.Select(traceCoverage.Describe).ShouldBe(["Inner --GfGo [guard]--> Away", "Away --GfBack--> Outer"], ignoreOrder: true);
    await Task.CompletedTask;
  }

  public static async Task OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder()
  {
    TraceCoverage traceCoverage = new(SplitRefusalMachine.Definition());
    SplitRefusalMachine splitRefusalMachine = new();
    traceCoverage.Observe(splitRefusalMachine);
    MachineStep? lastMachineStep = null;
    IMachineStepObserver machineStepObserver = splitRefusalMachine.MachineStepObserver!;
    splitRefusalMachine.MachineStepObserver = new LastStep(machineStepObserver, machineStep => lastMachineStep = machineStep);
    splitRefusalMachine.Start(new GuardFallContext());

    splitRefusalMachine.Send(new SrPing());
    lastMachineStep!.MachineStepOutcome.ShouldBe(MachineStepOutcome.Refused);
    lastMachineStep.Reason.ShouldBe("a refuses ping");

    traceCoverage.Report().UnexercisedRefusals.Select(static declaredRefusal => declaredRefusal.ToString()).ShouldBe(["B1: SrPing / refuse"]);
    await Task.CompletedTask;
  }

  private sealed class LastStep(IMachineStepObserver machineStepObserver, Action<MachineStep> onStep) : IMachineStepObserver
  {
    public void OnStep(MachineStep machineStep)
    {
      machineStepObserver.OnStep(machineStep);
      onStep(machineStep);
    }
  }

  public static async Task CompoundTransitions_Should_ReportOnlyTheSelectedBranch()
  {
    BranchLogMachine branchLogMachine = new();
    TraceCoverage traceCoverage = new(BranchLogMachine.Definition());
    traceCoverage.Observe(branchLogMachine);
    branchLogMachine.Start(new BranchLog());
    MachineStep junctionMachineStep = branchLogMachine.Send(new ViaJunction())!;
    branchLogMachine.Send(new Reset());
    MachineStep choiceMachineStep = branchLogMachine.Send(new ViaChoice())!;

    junctionMachineStep.FiredTransitions.Select(static firedTransition => firedTransition.Source).ShouldBe(["Home", "static"]);
    junctionMachineStep.FiredTransitions[1].Ordinal.ShouldBe(1);
    choiceMachineStep.FiredTransitions.Select(static firedTransition => firedTransition.Source).ShouldBe(["Home", "dynamic"]);
    choiceMachineStep.FiredTransitions[1].Ordinal.ShouldBe(0);
    await Task.CompletedTask;
  }

  public static async Task StandaloneTraces_Should_CoverAllRowsExceptEntryAndExitPoints()
  {
    TraceCoverage traceCoverage = new(InnerLogMachine.Definition());
    InnerLogMachine innerLogMachine = new();
    traceCoverage.Observe(innerLogMachine);
    innerLogMachine.Start(new SubCtx { Raise = signal => innerLogMachine.Send(signal) });
    innerLogMachine.Send(new SubShared());
    innerLogMachine.Send(new SubPing());

    InnerLogMachine finishingInnerLogMachine = new();
    traceCoverage.Observe(finishingInnerLogMachine);
    finishingInnerLogMachine.Start(new SubCtx());
    finishingInnerLogMachine.Send(new SubFinish());

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverageReport.DeclaredTransitionCount.ShouldBe(4);
    traceCoverageReport.UnexercisedTransitions.ShouldBeEmpty();
    traceCoverageReport.IsComplete.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task FirstHistoryEntry_Should_CreditTheDefaultRow()
  {
    NestLogMachine nestLogMachine = new();
    nestLogMachine.Restore(Nest.Out, new NestLog());
    TraceCoverage traceCoverage = new(NestLogMachine.Definition());
    traceCoverage.Observe(nestLogMachine);
    Transition historyTransition = traceCoverage.DeclaredTransitions.Single(transition => traceCoverage.Describe(transition) == "Outer.H --> B");

    nestLogMachine.Send(new NestBack());

    traceCoverage.Report().UnexercisedTransitions.ShouldNotContain(historyTransition);
    await Task.CompletedTask;
  }

  public static async Task ActivityEndingBeforeRegionFinal_Should_NotBeUnmatched()
  {
    TimeSpan timeout = TimeSpan.FromSeconds(10);
    CompositeDoMachine compositeDoMachine = new();
    CompositeDoCtx compositeDoCtx = new();
    TraceCoverage traceCoverage = new(CompositeDoMachine.Definition());
    TaskCompletionSource<MachineStep> activityEndTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    IMachineStepObserver coverageMachineStepObserver = traceCoverage.Observe(compositeDoMachine);
    compositeDoMachine.MachineStepObserver = new LastStep(coverageMachineStepObserver, machineStep =>
    {
      if (machineStep.Signal is DoActivityCompleted)
      {
        activityEndTaskCompletionSource.SetResult(machineStep);
      }
    });
    compositeDoMachine.Start(compositeDoCtx);
    ProbeRun probeRun = await compositeDoCtx.ActivityProbe.RunAsync(0);
    probeRun.ResultTaskCompletionSource.SetResult(1);

    MachineStep endMachineStep = await activityEndTaskCompletionSource.Task.WaitAsync(timeout);
    endMachineStep.FiredTransitions.ShouldBeEmpty();
    traceCoverage.Report().UnmatchedSteps.ShouldBeEmpty();

    await compositeDoMachine.SendAsync(new BoxNext()).WaitAsync(timeout);
    await compositeDoMachine.Completion.WaitAsync(timeout);
  }

  public static async Task ChildRefusal_Should_NotBeUnmatchedInTheHost()
  {
    RsHostMachine rsHostMachine = new();
    TraceCoverage traceCoverage = new(RsHostMachine.Definition());
    traceCoverage.Observe(rsHostMachine);
    rsHostMachine.Start(new RefusalLog());
    rsHostMachine.Send(new RsEnter());

    MachineStep machineStep = rsHostMachine.Send(new RsTap())!;

    machineStep.Reason.ShouldBe("inner refuses tap");
    traceCoverage.Report().UnmatchedSteps.ShouldBeEmpty();
    await Task.CompletedTask;
  }

  public static async Task CompositeInternalAndParallelRows_Should_AllCount()
  {
    OrthoLogMachine orthoLogMachine = new();
    TraceCoverage traceCoverage = new(OrthoLogMachine.Definition());
    traceCoverage.Observe(orthoLogMachine);
    orthoLogMachine.Start(new OrthoLog());
    orthoLogMachine.Send(new OrthoGo());
    orthoLogMachine.Send(new OrthoStep());
    orthoLogMachine.Send(new OrthoTick());

    string[] gaps = [.. traceCoverage.Report().UnexercisedTransitions.Select(traceCoverage.Describe)];
    gaps.ShouldNotContain("Busy --OrthoTick--> (internal)");
    gaps.ShouldNotContain("A1 --OrthoStep--> A2");
    gaps.ShouldNotContain("B1 --OrthoStep--> B2");
    await Task.CompletedTask;
  }

  public static async Task ViolationAfterCompletion_Should_FollowTheSignalInTheSameStep()
  {
    EntryBreakMachine entryBreakMachine = new();
    TraceCoverage traceCoverage = new(EntryBreakMachine.Definition());
    traceCoverage.Observe(entryBreakMachine);
    entryBreakMachine.Start(new EntryBreakCtx());
    MachineStep machineStep = entryBreakMachine.Send(new EntryBreakGo())!;

    machineStep.FiredTransitions.Select(static firedTransition => firedTransition.Source).ShouldBe(["First", "Second", "Box"]);
    traceCoverage.Report().UnexercisedTransitions.Count.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task FiredTransitions_Should_OnlyBeCollectedWhileObserved()
  {
    GateLogMachine gateLogMachine = new();
    Recorder recorder = new();
    gateLogMachine.MachineStepObserver = recorder;
    gateLogMachine.Start(new RefusalLog());
    gateLogMachine.Send(new GateGo());
    gateLogMachine.MachineStepObserver = null;

    gateLogMachine.Send(new GateStop())!.FiredTransitions.ShouldBeEmpty();
    recorder.Steps[0].FiredTransitions.Single().PseudostateKind.ShouldBe(TimeWarp.Ramani.Uml.PseudostateKind.Initial);
    recorder.Steps[1].FiredTransitions.Single().Source.ShouldBe("Idle");
    await Task.CompletedTask;
  }

  public static async Task Observe_Should_ChainTheObserverAlreadySet()
  {
    TraceCoverage traceCoverage = new(GateLogMachine.Definition());
    Recorder recorder = new();
    GateLogMachine gateLogMachine = new() { MachineStepObserver = recorder };

    IMachineStepObserver machineStepObserver = traceCoverage.Observe(gateLogMachine);
    gateLogMachine.Start(new RefusalLog());
    gateLogMachine.Send(new GateGo());

    gateLogMachine.MachineStepObserver.ShouldBeSameAs(machineStepObserver);
    recorder.Steps.Count.ShouldBe(2);
    traceCoverage.Report().StepCount.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task Observe_AfterRestore_Should_StartFromTheRestoredConfiguration()
  {
    TraceCoverage traceCoverage = new(TaskPhaseMachine.Definition());
    TaskPhaseMachine taskPhaseMachine = new();
    taskPhaseMachine.Restore(TaskPhase.Done, new TaskContext());
    traceCoverage.Observe(taskPhaseMachine);

    taskPhaseMachine.Send(new Collect());

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverageReport.UnmatchedSteps.ShouldBeEmpty();
    traceCoverageReport.UnexercisedTransitions.Select(traceCoverage.Describe).ShouldNotContain("Done --Collect--> Collected");
    await Task.CompletedTask;
  }

  public static async Task Observe_Should_RefuseAMachineOfAnotherDefinition()
  {
    TraceCoverage traceCoverage = new(TaskPhaseMachine.Definition());

    Should.Throw<ArgumentException>(() => traceCoverage.Observe(new GateLogMachine()))
      .Message.ShouldContain("Machine 'gate-log' is not machine 'task-phase'");
    await Task.CompletedTask;
  }
}
