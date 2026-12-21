#region Purpose
// Task 027: TraceCoverage on small machines: transitions and refusals exercised or not, ignored and
// unexplained steps, a journal-style Record, and Observe's attach rules.
#endregion

#region Design
// GuardedSubstateRow_Should_NotHideItsContainersRow:
// Review round 1, M1: Inner's GfGo row is guarded with no Else, so a failed guard hands GfGo to Outer.
// Both rows reach Away; the step proves neither, and Outer's row is not reported as simply unexercised.
//
// OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder:
// Review round 1, M2: both regions refuse SrPing; the runtime answers with region a's (configuration
// order), so that refusal is the exercised one even though region b's is deeper.
//
// Record_Should_ExplainJournaledSteps:
// A host that holds the configurations already (a journal) records steps without a machine.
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
    traceCoverageReport.UnprovenTransitions.Select(traceCoverage.Describe).ShouldBe(["Outer --GfGo--> Away", "Inner --GfGo [guard]--> Away"], ignoreOrder: true);
    traceCoverageReport.UnexercisedTransitions.Select(traceCoverage.Describe).ShouldBe(["Away --GfBack--> Outer"]);
    traceCoverageReport.AmbiguousSteps.ShouldHaveSingleItem().Description.ShouldStartWith("Inner + GfGo: 2 explanations");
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

  public static async Task Record_Should_ExplainJournaledSteps()
  {
    TraceCoverage traceCoverage = new(TaskPhaseMachine.Definition());
    MachineConfiguration backlogMachineConfiguration = new(["Backlog"]);
    MachineConfiguration toDoMachineConfiguration = new(["ToDo"]);

    traceCoverage.Record(MachineConfiguration.EmptyMachineConfiguration, new MachineStep(Signal: null, MachineStepOutcome.Started, backlogMachineConfiguration));
    traceCoverage.Record(backlogMachineConfiguration, new MachineStep(new MoveToDo(), MachineStepOutcome.Taken, toDoMachineConfiguration));
    traceCoverage.Record(toDoMachineConfiguration, new MachineStep(new MoveInProgress(), MachineStepOutcome.Taken, new MachineConfiguration(["InProgress"])));

    TraceCoverageReport traceCoverageReport = traceCoverage.Report();
    traceCoverage.DeclaredTransitions.Count.ShouldBe(16);
    traceCoverageReport.UnexercisedTransitions.Select(traceCoverage.Describe).ShouldNotContain("Backlog --MoveToDo--> ToDo");
    traceCoverageReport.UnexercisedTransitions.Count.ShouldBe(15);
    traceCoverageReport.UnmatchedSteps.ShouldHaveSingleItem().Description.ShouldBe("ToDo + MoveInProgress: taken, but no declared transition reaches InProgress");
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
