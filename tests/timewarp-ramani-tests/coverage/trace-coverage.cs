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

    public void OnStep(MachineStep step) => Steps.Add(step);
  }

  public static async Task PartialTrace_Should_ListUnexercisedTransitionsAndIgnoredSteps()
  {
    TraceCoverage coverage = new(GateLogMachine.Definition());
    GateLogMachine machine = new();
    coverage.Observe(machine);
    machine.Start(new RefusalLog());

    machine.Send(new GateStop());
    machine.Send(new GatePoke());
    machine.Send(new GatePing());
    machine.Send(new GateGo());
    machine.Send(new GatePing());

    TraceCoverageReport report = coverage.Report();
    report.StepCount.ShouldBe(6);
    report.DeclaredTransitionCount.ShouldBe(3);
    report.DeclaredRefusalCount.ShouldBe(3);
    report.Lines.ShouldBe
    ([
      "transition not exercised: Idle --GatePoke [guard]--> (internal)",
      "transition not exercised: Busy --GateStop--> Idle",
      "step matches no declaration: Idle + GatePing: ignored",
    ]);
    report.UnexercisedRefusals.ShouldBeEmpty();
    report.IsComplete.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task FullTrace_Should_BeComplete()
  {
    TraceCoverage coverage = new(GateLogMachine.Definition());
    GateLogMachine machine = new();
    coverage.Observe(machine);
    RefusalLog log = new();
    machine.Start(log);

    machine.Send(new GateStop());
    machine.Send(new GatePoke());
    log.AllowPoke = true;
    machine.Send(new GatePoke());
    machine.Send(new GateGo());
    machine.Send(new GatePing());
    machine.Send(new GateStop());

    TraceCoverageReport report = coverage.Report();
    report.Lines.ShouldBeEmpty();
    report.IsComplete.ShouldBeTrue();
    await Task.CompletedTask;
  }

  public static async Task Refusals_Should_BeCountedPerDeclaration()
  {
    TraceCoverage coverage = new(GateLogMachine.Definition());
    GateLogMachine machine = new();
    coverage.Observe(machine);
    machine.Start(new RefusalLog());

    machine.Send(new GateStop());

    coverage.DeclaredRefusals.Select(static refusal => refusal.ToString()).ShouldBe(["Idle: GateStop / refuse", "Idle: GatePoke / refuse", "Busy: others / refuse"]);
    coverage.Report().UnexercisedRefusals.Select(static refusal => refusal.ToString()).ShouldBe(["Idle: GatePoke / refuse", "Busy: others / refuse"]);
    new DeclaredRefusal(State: null, SignalType: null).ToString().ShouldBe("machine: others / refuse");
    await Task.CompletedTask;
  }

  public static async Task GuardedSubstateRow_Should_NotHideItsContainersRow()
  {
    TraceCoverage coverage = new(GuardFallMachine.Definition());
    GuardFallMachine machine = new();
    coverage.Observe(machine);
    machine.Start(new GuardFallContext { InnerAllowed = false });

    machine.Send(new GfGo());
    machine.Configuration.ActiveStates.ShouldBe(["Away"]);

    TraceCoverageReport report = coverage.Report();
    report.UnprovenTransitions.Select(coverage.Describe).ShouldBe(["Outer --GfGo--> Away", "Inner --GfGo [guard]--> Away"], ignoreOrder: true);
    report.UnexercisedTransitions.Select(coverage.Describe).ShouldBe(["Away --GfBack--> Outer"]);
    report.AmbiguousSteps.ShouldHaveSingleItem().Description.ShouldStartWith("Inner + GfGo: 2 explanations");
    await Task.CompletedTask;
  }

  public static async Task OrthogonalRefusal_Should_CreditTheRefusalInConfigurationOrder()
  {
    TraceCoverage coverage = new(SplitRefusalMachine.Definition());
    SplitRefusalMachine machine = new();
    coverage.Observe(machine);
    MachineStep? last = null;
    IMachineStepObserver observer = machine.StepObserver!;
    machine.StepObserver = new LastStep(observer, step => last = step);
    machine.Start(new GuardFallContext());

    machine.Send(new SrPing());
    last!.Outcome.ShouldBe(MachineStepOutcome.Refused);
    last.Reason.ShouldBe("a refuses ping");

    coverage.Report().UnexercisedRefusals.Select(static refusal => refusal.ToString()).ShouldBe(["B1: SrPing / refuse"]);
    await Task.CompletedTask;
  }

  private sealed class LastStep(IMachineStepObserver inner, Action<MachineStep> onStep) : IMachineStepObserver
  {
    public void OnStep(MachineStep step)
    {
      inner.OnStep(step);
      onStep(step);
    }
  }

  public static async Task Record_Should_ExplainJournaledSteps()
  {
    TraceCoverage coverage = new(TaskPhaseMachine.Definition());
    MachineConfiguration backlog = new(["Backlog"]);
    MachineConfiguration toDo = new(["ToDo"]);

    coverage.Record(MachineConfiguration.Empty, new MachineStep(Signal: null, MachineStepOutcome.Started, backlog));
    coverage.Record(backlog, new MachineStep(new MoveToDo(), MachineStepOutcome.Taken, toDo));
    coverage.Record(toDo, new MachineStep(new MoveInProgress(), MachineStepOutcome.Taken, new MachineConfiguration(["InProgress"])));

    TraceCoverageReport report = coverage.Report();
    coverage.DeclaredTransitions.Count.ShouldBe(16);
    report.UnexercisedTransitions.Select(coverage.Describe).ShouldNotContain("Backlog --MoveToDo--> ToDo");
    report.UnexercisedTransitions.Count.ShouldBe(15);
    report.UnmatchedSteps.ShouldHaveSingleItem().Description.ShouldBe("ToDo + MoveInProgress: taken, but no declared transition reaches InProgress");
    await Task.CompletedTask;
  }

  public static async Task Observe_Should_ChainTheObserverAlreadySet()
  {
    TraceCoverage coverage = new(GateLogMachine.Definition());
    Recorder recorder = new();
    GateLogMachine machine = new() { StepObserver = recorder };

    IMachineStepObserver observer = coverage.Observe(machine);
    machine.Start(new RefusalLog());
    machine.Send(new GateGo());

    machine.StepObserver.ShouldBeSameAs(observer);
    recorder.Steps.Count.ShouldBe(2);
    coverage.Report().StepCount.ShouldBe(2);
    await Task.CompletedTask;
  }

  public static async Task Observe_AfterRestore_Should_StartFromTheRestoredConfiguration()
  {
    TraceCoverage coverage = new(TaskPhaseMachine.Definition());
    TaskPhaseMachine machine = new();
    machine.Restore(TaskPhase.Done, new TaskContext());
    coverage.Observe(machine);

    machine.Send(new Collect());

    TraceCoverageReport report = coverage.Report();
    report.UnmatchedSteps.ShouldBeEmpty();
    report.UnexercisedTransitions.Select(coverage.Describe).ShouldNotContain("Done --Collect--> Collected");
    await Task.CompletedTask;
  }

  public static async Task Observe_Should_RefuseAMachineOfAnotherDefinition()
  {
    TraceCoverage coverage = new(TaskPhaseMachine.Definition());

    Should.Throw<ArgumentException>(() => coverage.Observe(new GateLogMachine()))
      .Message.ShouldContain("Machine 'gate-log' is not machine 'task-phase'");
    await Task.CompletedTask;
  }
}
