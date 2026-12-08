#region Purpose
// Task 027: the trace coverage report over every example machine's trace file. Each test pins the
// machine's report, so a new gap (or a closed one) shows up as a diff here. These checks cover the
// declared traces, not every possible history.
#endregion
#region Design
// The failure assumption of task 027 holds: every example machine has gaps. Ignored steps the traces
// send on purpose (discard traces) are listed as unmatched; ambiguous steps and unproven transitions are
// guarded rows the report cannot tell apart from configurations (documentation/trace-coverage.md).
//
// OracleRun_Should_ReportItsGaps:
// The doActivity pump runs beside the trace, so the order the ignored steps are first seen in varies.
#endregion

using RamaniExamples;
using RamaniExamples.Claims;
using RamaniExamples.TaskStores;

namespace RamaniMachineTests;

[TestTag("Machine")]
public class ExampleTraceCoverage_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ExampleTraceCoverage_Given_>();

  private static async Task<string[]> LinesAsync
  (
    StateMachineDefinition stateMachineDefinition,
    Type tracesType,
    IReadOnlyDictionary<Type, StateMachineDefinition>? submachines = null
  )
  {
    TraceCoverageReport traceCoverageReport = await TraceCoverageScope.RunAsync(stateMachineDefinition, tracesType, submachines);
    return [.. traceCoverageReport.Lines];
  }

  public static async Task TaskPhase_Should_ReportItsGaps() =>
    (await LinesAsync(TaskPhaseMachine.Definition(), typeof(TaskPhaseTrace_Given_))).ShouldBe
    ([
      "transition not exercised: Backlog --Archive--> Archived",
      "transition not exercised: ToDo --Archive--> Archived",
      "transition not exercised: Claimed --MoveBacklog--> Backlog",
      "transition not exercised: Claimed --Archive--> Archived",
      "transition not exercised: Done --MoveInProgress--> InProgress",
      "transition not exercised: Done --Archive--> Archived",
      "step matches no declaration: Backlog + MoveInProgress: ignored",
      "step matches no declaration: ToDo + MoveInProgress: ignored",
      "step matches no declaration: Claimed + Claim: ignored",
      "step matches no declaration: Collected + MoveInProgress: ignored",
      "step matches no declaration: Archived + MoveToDo: ignored",
    ]);

  public static async Task HumanMerge_Should_ReportItsGaps() =>
    (await LinesAsync(HumanMergeMachine.Definition(), typeof(HumanMergeTrace_Given_))).ShouldBe
    ([
      "transition not exercised: Refused --WalkReachedGate [guard]--> AwaitingHumanMerge",
      "step matches no declaration: Refused + MergeVerb: ignored",
      "step matches no declaration: Finished + MergeVerb: ignored",
      "step matches no declaration: AwaitingHumanMerge + MergeVerb: ignored",
    ]);

  public static async Task ReviewLoop_Should_ReportItsGaps() =>
    (await LinesAsync(ReviewLoopMachine.Definition(), typeof(ReviewLoopTrace_Given_))).ShouldBe
    ([
      "transition not exercised: Reviewing.H* --> Classify",
    ]);

  public static async Task Claim_Should_ReportItsGaps() =>
    (await LinesAsync(ClaimMachine.Definition(), typeof(ClaimTrace_Given_))).ShouldBe
    ([
      "transition not exercised: Free --Claim--> Claimed",
      "transition not exercised: Reserved --Steal--> Claimed",
      "transition not proven: Claimed --Claim [guard]--> (internal)",
      "transition not proven: Claimed --Claim [guard]--> (internal) #2",
      "transition not proven: Claimed --Claim [else]--> (internal)",
      "transition not proven: Claimed --Steal [guard]--> Claimed",
      "transition not proven: Claimed --Steal [else]--> (internal)",
      "transition not proven: Claimed --UpdateLocation [guard]--> (internal)",
      "transition not proven: Claimed --UpdateLocation [else]--> (internal)",
      "step is ambiguous: Claimed + Claim: 3 explanations: Claimed --Claim [guard]--> (internal) | Claimed --Claim [guard]--> (internal) #2 | Claimed --Claim [else]--> (internal)",
      "step is ambiguous: Claimed + Steal: 2 explanations: Claimed --Steal [guard]--> Claimed | Claimed --Steal [else]--> (internal)",
      "step is ambiguous: Claimed + UpdateLocation: 2 explanations: Claimed --UpdateLocation [guard]--> (internal) | Claimed --UpdateLocation [else]--> (internal)",
    ]);

  public static async Task OracleRun_Should_ReportItsGaps() =>
    (await LinesAsync(OracleRunMachine.Definition(), typeof(OracleRunTrace_Given_))).ShouldBe
    ([
      "transition not exercised: ParkedBlocked --StopRequested--> Stopped",
      "step matches no declaration: Done + Heartbeat: ignored",
      "step matches no declaration: Done + LivenessReport: ignored",
    ], ignoreOrder: true);

  public static async Task StackedTaskSet_Should_ReportItsGaps() =>
    (
      await LinesAsync
      (
        StackedTaskSetMachine.Definition(),
        typeof(StackedTaskSetTrace_Given_),
        new Dictionary<Type, StateMachineDefinition> { [typeof(TaskWorkMachine)] = TaskWorkMachine.Definition() }
      )
    ).ShouldBe
    ([
      "transition not exercised: Walking.parked --via exit parked [guard]--> Walking",
      "transition not exercised: Walking.blocked --via exit blocked [else]--> Summarizing",
      "transition not proven: Walking.failed --via exit failed [guard]--> Stopped",
      "transition not proven: Walking.failed --via exit failed [else]--> Summarizing",
      "step matches no declaration: Walking + MasterMerged: ignored",
      "step is ambiguous: Walking + NodeFailed: 2 explanations: Walking.failed --via exit failed [guard]--> Stopped | Walking.failed --via exit failed [else]--> Summarizing",
    ]);

  public static async Task TaskStores_Should_ReportItsGaps() =>
    (await LinesAsync(TaskStoresMachine.Definition(), typeof(TaskStoresTrace_Given_))).ShouldBe
    ([
      "transition not exercised: NoPath --KanbanPathAdded [guard]--> Backlog",
      "transition not exercised: NoPath --KanbanPathAdded [guard]--> InProgress",
      "transition not exercised: NoPath --KanbanPathAdded [guard]--> Done",
      "transition not exercised: NoPath --KanbanPathAdded [guard]--> Archived",
      "transition not exercised: OnePath --KanbanMoved [guard]--> Backlog",
      "transition not exercised: OnePath --KanbanMoved [guard]--> Archived",
      "transition not exercised: MultiPath --KanbanPathAdded--> (internal)",
      "transition not exercised: MultiPath --KanbanPathRemoved [guard]--> Backlog",
      "transition not exercised: MultiPath --KanbanPathRemoved [guard]--> ToDo",
      "transition not exercised: MultiPath --KanbanPathRemoved [guard]--> Done",
      "transition not exercised: MultiPath --KanbanPathRemoved [guard]--> Archived",
      "transition not exercised: MultiPath --KanbanPathRemoved [guard]--> (internal)",
      "transition not exercised: NoWorktree --PrReadFailed--> PrUnread",
      "transition not exercised: WorktreeOnly --WorktreeRemoved--> NoWorktree",
      "transition not exercised: PrAbsent --PrOpened--> PrOpen",
      "transition not exercised: PrAbsent --WorktreeRemoved--> NoWorktree",
      "transition not exercised: PrOpen --PrClosedUnmerged--> PrClosed",
      "transition not exercised: PrOpen --WorktreeRemoved--> NoWorktree",
      "transition not exercised: PrMergedElsewhere --WorktreeRemoved--> NoWorktree",
      "transition not exercised: PrClosed --PrOpened--> PrOpen",
      "transition not exercised: PrClosed --WorktreeRemoved--> NoWorktree",
      "step matches no declaration: InProgress, Claimed, WorktreeOnly + KanbanPathAdded: ignored",
    ]);

  public static async Task TaskTransition_Should_ReportItsGaps() =>
    (await LinesAsync(TaskTransitionMachine.Definition(), typeof(TaskTransitionTrace_Given_))).ShouldBe
    ([
      "transition not exercised: Backlog --MoveToDo--> ToDo",
      "transition not exercised: Backlog --Claim--> Claimed",
      "transition not exercised: Backlog --Archive--> Archived",
      "transition not exercised: ToDo --MoveBacklog--> Backlog",
      "transition not exercised: ToDo --Claim--> Claimed",
      "transition not exercised: ToDo --MoveInProgress--> InProgress",
      "transition not exercised: ToDo --Archive--> Archived",
      "transition not exercised: Claimed --MoveBacklog--> Backlog",
      "transition not exercised: Claimed --MoveToDo--> ToDo",
      "transition not exercised: Claimed --MoveInProgress--> InProgress",
      "transition not exercised: Claimed --Archive--> Archived",
      "transition not exercised: InProgress --Archive--> Archived",
      "transition not exercised: PrOpen --MoveInProgress--> InProgress",
      "transition not exercised: Done --MoveInProgress--> InProgress",
      "transition not exercised: Done --Collect--> Collected",
      "transition not exercised: Done --Archive--> Archived",
      "step matches no declaration: Done + MoveDone: ignored",
      "step matches no declaration: InProgress + Abandon: ignored",
      "step matches no declaration: Merged + StackCascade: ignored",
      "step matches no declaration: Merged + MoveDone: ignored",
      "step matches no declaration: Archived + MoveToDo: ignored",
    ]);

  public static async Task WorktreeGc_Should_ReportItsGaps() =>
    (await LinesAsync(WorktreeGcMachine.Definition(), typeof(WorktreeGcTrace_Given_))).ShouldBe
    ([
      "transition not proven: Releasing --completion [guard]--> Removing",
      "transition not proven: Releasing --completion [else]--> DeletingBranch",
      "transition not proven: Removing --completion--> DeletingBranch",
      "step matches no declaration: Archived + GcRequest: ignored",
      "step matches no declaration: Merged + AbandonRequest: ignored",
    ]);
}
