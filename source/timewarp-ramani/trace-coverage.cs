#region Purpose
// Collect the transitions and refusals exercised by observed machine steps.
#endregion
#region Design
// Match generated row identities in declaration order within each source. Initial transitions
// are structural. Rows from entry points or to exit points run only inside a host and are
// excluded from standalone coverage. Exit rows still occupy their source's ordinal slots.
// Each tracker forwards to the previous observer and keeps the previous configuration for
// ignored signal diagnostics. The lock protects reports shared across traces and activity pumps.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private readonly Lock GateLock = new();
  private readonly List<Transition> Items = [];
  private readonly Dictionary<Transition, string> Labels = [];
  private readonly Dictionary<FiredTransition, Transition> Rows = [];
  private readonly Dictionary<string, State> StatesByName = new(StringComparer.Ordinal);
  private readonly List<DeclaredRefusal> RefusalItems = [];
  private readonly HashSet<Transition> ExercisedTransitions = [];
  private readonly HashSet<DeclaredRefusal> ExercisedRefusals = [];
  private readonly List<TraceCoverageStep> Unmatched = [];
  private int StepCount;

  public TraceCoverage(StateMachineDefinition stateMachineDefinition)
  {
    ArgumentNullException.ThrowIfNull(stateMachineDefinition);
    StateMachineDefinition = stateMachineDefinition;
    foreach (Region region in stateMachineDefinition.Regions)
    {
      Index(region);
    }

    if (stateMachineDefinition.RefuseOthersDelegate is not null)
    {
      RefusalItems.Add(new DeclaredRefusal(State: null, SignalType: null));
    }

    Dictionary<string, int> seen = new(StringComparer.Ordinal);
    foreach (Transition transition in Items)
    {
      string label = Label(transition);
      int count = seen.TryGetValue(label, out int previous) ? previous + 1 : 1;
      seen[label] = count;
      Labels.Add(transition, count == 1 ? label : $"{label} #{count}");
    }
  }

  public StateMachineDefinition StateMachineDefinition { get; }

  public IReadOnlyList<Transition> DeclaredTransitions => Items;

  public IReadOnlyList<DeclaredRefusal> DeclaredRefusals => RefusalItems;

  public IMachineStepObserver Observe<TContext>(IRestorableMachine<TContext> restorableMachine)
  {
    ArgumentNullException.ThrowIfNull(restorableMachine);
    if (!string.Equals(restorableMachine.Name, StateMachineDefinition.Name, StringComparison.Ordinal))
    {
      throw new ArgumentException($"Machine '{restorableMachine.Name}' is not machine '{StateMachineDefinition.Name}', which this coverage reports on.", nameof(restorableMachine));
    }

    Tracker tracker = new(this, restorableMachine.MachineConfiguration, restorableMachine.MachineStepObserver);
    restorableMachine.MachineStepObserver = tracker;
    return tracker;
  }

  private void Record(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep)
  {
    ArgumentNullException.ThrowIfNull(beforeMachineConfiguration);
    ArgumentNullException.ThrowIfNull(machineStep);
    lock (GateLock)
    {
      StepCount++;
      foreach (FiredTransition firedTransition in machineStep.FiredTransitions)
      {
        if (firedTransition.PseudostateKind != PseudostateKind.Initial)
        {
          ExercisedTransitions.Add(Rows[firedTransition]);
        }
      }

      if (machineStep.MachineStepOutcome == MachineStepOutcome.Ignored)
      {
        AddUnmatched(beforeMachineConfiguration, machineStep, "ignored");
      }
      else if (machineStep.MachineStepOutcome == MachineStepOutcome.Refused && machineStep.MachineConfiguration.Submachines is null)
      {
        CreditRefusal(beforeMachineConfiguration, machineStep);
      }
    }
  }

  public TraceCoverageReport Report()
  {
    lock (GateLock)
    {
      List<Transition> transitions = [];
      foreach (Transition transition in Items)
      {
        if (!ExercisedTransitions.Contains(transition))
        {
          transitions.Add(transition);
        }
      }

      List<DeclaredRefusal> refusals = [];
      foreach (DeclaredRefusal declaredRefusal in RefusalItems)
      {
        if (!ExercisedRefusals.Contains(declaredRefusal))
        {
          refusals.Add(declaredRefusal);
        }
      }

      return new TraceCoverageReport(StateMachineDefinition.Name, StepCount, Items.Count, RefusalItems.Count, transitions, refusals, [.. Unmatched], Describe);
    }
  }

  public string Describe(Transition transition)
  {
    ArgumentNullException.ThrowIfNull(transition);
    return Labels.TryGetValue(transition, out string? label) ? label : Label(transition);
  }

  private void Index(Region region)
  {
    Dictionary<Vertex, int> ordinals = [];
    foreach (Transition transition in region.Transitions)
    {
      Vertex sourceVertex = transition.SourceVertex is ConnectionPointReference connectionPointReference
        ? connectionPointReference.OwnerState
        : transition.SourceVertex;
      PseudostateKind? pseudostateKind = (sourceVertex as Pseudostate)?.PseudostateKind;
      if (pseudostateKind is PseudostateKind.Initial or PseudostateKind.EntryPoint)
      {
        continue;
      }

      string source = pseudostateKind is PseudostateKind.ShallowHistory or PseudostateKind.DeepHistory
        ? region.State!.Name!
        : sourceVertex.Name!;
      int ordinal = ordinals.GetValueOrDefault(sourceVertex);
      ordinals[sourceVertex] = ordinal + 1;
      Rows.Add(new FiredTransition(source, ordinal, pseudostateKind), transition);
      if (transition.TargetVertex is not Pseudostate { PseudostateKind: PseudostateKind.ExitPoint })
      {
        Items.Add(transition);
      }
    }

    foreach (Vertex vertex in region.Subvertices)
    {
      if (vertex is not State state)
      {
        continue;
      }

      StatesByName[state.Name!] = state;
      foreach (StateRefusal stateRefusal in state.Refusals)
      {
        RefusalItems.Add(new DeclaredRefusal(state, stateRefusal.Trigger.SignalType));
      }

      if (state.RefuseOthersDelegate is not null)
      {
        RefusalItems.Add(new DeclaredRefusal(state, SignalType: null));
      }

      foreach (Region ownedRegion in state.Regions)
      {
        Index(ownedRegion);
      }
    }
  }

  private static string Label(Transition transition)
  {
    string trigger = transition switch
    {
      { SourceVertex: ConnectionPointReference exitConnectionPointReference } => $"via exit {exitConnectionPointReference.Name}",
      { FaultType: Type faultType } => $"fault {faultType.Name}",
      { Triggers.Count: > 0 } => string.Join("|", transition.Triggers.Select(static trigger => trigger.Name)),
      { SourceVertex: State } => "completion",
      _ => string.Empty,
    };
    string guard = transition.GuardConstraint switch
    {
      null => string.Empty,
      { IsElse: true } => "[else]",
      _ => "[guard]",
    };
    string arrow = (trigger, guard) switch
    {
      ("", "") => "-->",
      (_, "") => $"--{trigger}-->",
      ("", _) => $"--{guard}-->",
      _ => $"--{trigger} {guard}-->",
    };
    string target = transition.TransitionKind == TransitionKind.Internal ? "(internal)" : VertexLabel(transition.TargetVertex);
    return $"{VertexLabel(transition.SourceVertex)} {arrow} {target}";
  }

  private static string VertexLabel(Vertex vertex) => vertex switch
  {
    ConnectionPointReference connectionPointReference => $"{connectionPointReference.OwnerState.Name}.{connectionPointReference.Name}",
    Pseudostate { PseudostateKind: PseudostateKind.ShallowHistory } historyPseudostate => $"{historyPseudostate.ContainerRegion?.State?.Name}.H",
    Pseudostate { PseudostateKind: PseudostateKind.DeepHistory } historyPseudostate => $"{historyPseudostate.ContainerRegion?.State?.Name}.H*",
    Pseudostate { PseudostateKind: PseudostateKind.Initial } initialPseudostate => $"{initialPseudostate.ContainerRegion?.State?.Name ?? "machine"}.initial",
    _ => vertex.Name ?? "?",
  };

  private sealed class Tracker : IMachineStepObserver
  {
    private readonly TraceCoverage TraceCoverage;
    private readonly IMachineStepObserver? NextMachineStepObserver;
    private MachineConfiguration BeforeMachineConfiguration;

    public Tracker(TraceCoverage traceCoverage, MachineConfiguration beforeMachineConfiguration, IMachineStepObserver? nextMachineStepObserver)
    {
      TraceCoverage = traceCoverage;
      BeforeMachineConfiguration = beforeMachineConfiguration;
      NextMachineStepObserver = nextMachineStepObserver;
    }

    public void OnStep(MachineStep machineStep)
    {
      NextMachineStepObserver?.OnStep(machineStep);
      TraceCoverage.Record(BeforeMachineConfiguration, machineStep);
      BeforeMachineConfiguration = machineStep.MachineConfiguration;
    }
  }
}
