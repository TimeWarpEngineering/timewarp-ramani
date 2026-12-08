#region Purpose
// Trace coverage (task 027): which declared transitions and refusals of a machine the observed traces
// exercised, and which observed steps no declaration explains. Complements `.Exhaustive()`, which proves
// every (state, signal) pair is decided but says nothing about which decisions a test ever ran.
#endregion
#region Design
// Inspired by Specter's given/when/expect scenarios (Akili eval 2026-11-12-specter.md); Specter itself is
// not adopted. A generated machine reports a step as (signal, outcome, configuration after), not as the
// transition it fired, so coverage is inferred: for each step the collector searches the built
// definition for the declared transitions that lead from the configuration before the step to the one
// after it (trace-coverage.explain.cs). Emitting the fired transition from the generator would be exact,
// but it changes every generated machine for a test-side report; inference needs no generator change and
// also works on a journal, where consecutive rows give the before and after configurations (Record).
//
// Items: every transition of every region except a region's initial transition (an `.Initial(...)` is
// structure, not a decision a trace chooses), and every refusal (DeclaredRefusal). Deferrals are not
// items. A step credits the transitions every explanation of it shares. A transition that only some
// explanations use is "not proven" rather than "not exercised": two guarded completions that end in the
// same configuration cannot be told apart from configurations. When explanations disagree on the
// triggered transition the step is listed as ambiguous (two guarded internal rows on one signal, or a
// submachine exit without the submachine's definition). Ignored steps and steps with no explanation are
// unmatched.
//
// Observe attaches to a machine and chains the observer already set. It takes the machine's
// configuration at attach time as the configuration before the first step, so attach before Start or
// after Restore (Restore reports no step). A submachine's definition is optional: given, the host asks a
// child collector which exit the submachine left by (it is not reported on; its steps are the host's). Record is the same entry point for a host that already holds
// the before and after configurations. Both lock, because a machine with a doActivity reports steps
// from its pump.
//
// AOT: no reflection; Type.IsAssignableFrom on the declared trigger types only.
//
// TraceCoverage:
// Collects observed steps of one machine and reports which declared transitions and refusals they
// exercised (task 027).
//
// TraceCoverage constructor:
// Creates a collector for a built machine definition.
// One level: a submachine's own submachine states keep every exit as a possible explanation.
//
// Definition:
// Gets the definition this collector reports on.
//
// DeclaredTransitions:
// Gets the declared transitions this collector counts: every transition except a region's initial
// transition, in declaration order.
//
// DeclaredRefusals:
// Gets the declared refusals this collector counts, in declaration order.
//
// Observe:
// Attaches the collector to a machine, in front of the observer it already has. Attach before
// `Start`, or after `Restore`: the machine's configuration now is the configuration before its
// next step.
//
// Report:
// Returns what the observed steps left unexercised and which of them no declaration explains.
//
// Describe:
// Describes a declared transition as one line: `Claimed --MoveInProgress--> InProgress`, with
// `[guard]` or `[else]` after a guarded trigger and `#2` after a repeated line.
#endregion

namespace TimeWarp.Ramani;

public sealed partial class TraceCoverage
{
  private readonly Lock GateLock = new();
  private readonly List<Transition> Items = [];
  private readonly Dictionary<Transition, string> Labels = [];
  private readonly Dictionary<Vertex, List<Transition>> OutgoingBy = [];
  private readonly Dictionary<string, State> StatesByName = new(StringComparer.Ordinal);
  private readonly List<DeclaredRefusal> RefusalItems = [];
  private readonly HashSet<Transition> ExercisedTransitions = [];
  private readonly HashSet<Transition> PossiblyExercised = [];
  private readonly Dictionary<Type, TraceCoverage> Children = [];
  private readonly HashSet<DeclaredRefusal> ExercisedRefusals = [];
  private readonly List<TraceCoverageStep> Unmatched = [];
  private readonly List<TraceCoverageStep> Ambiguous = [];
  private int StepCount;

  public TraceCoverage(StateMachineDefinition stateMachineDefinition, IReadOnlyDictionary<Type, StateMachineDefinition>? submachines = null)
  {
    ArgumentNullException.ThrowIfNull(stateMachineDefinition);
    StateMachineDefinition = stateMachineDefinition;
    foreach (KeyValuePair<Type, StateMachineDefinition> submachineKeyValuePair in submachines ?? new Dictionary<Type, StateMachineDefinition>())
    {
      Children.Add(submachineKeyValuePair.Key, new TraceCoverage(submachineKeyValuePair.Value));
    }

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

  public void Record(MachineConfiguration beforeMachineConfiguration, MachineStep machineStep)
  {
    ArgumentNullException.ThrowIfNull(beforeMachineConfiguration);
    ArgumentNullException.ThrowIfNull(machineStep);
    lock (GateLock)
    {
      StepCount++;
      Explain(beforeMachineConfiguration, machineStep);
    }
  }

  public TraceCoverageReport Report()
  {
    lock (GateLock)
    {
      List<Transition> transitions = [];
      List<Transition> unproven = [];
      foreach (Transition transition in Items)
      {
        if (!ExercisedTransitions.Contains(transition))
        {
          (PossiblyExercised.Contains(transition) ? unproven : transitions).Add(transition);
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

      return new TraceCoverageReport(StateMachineDefinition.Name, StepCount, Items.Count, RefusalItems.Count, transitions, unproven, refusals, [.. Unmatched], [.. Ambiguous], Describe);
    }
  }

  public string Describe(Transition transition)
  {
    ArgumentNullException.ThrowIfNull(transition);
    return Labels.TryGetValue(transition, out string? label) ? label : Label(transition);
  }

  private void Index(Region region)
  {
    foreach (Transition transition in region.Transitions)
    {
      if (!OutgoingBy.TryGetValue(transition.SourceVertex, out List<Transition>? outgoing))
      {
        outgoing = [];
        OutgoingBy.Add(transition.SourceVertex, outgoing);
      }

      outgoing.Add(transition);
      if (transition.SourceVertex is not Pseudostate { PseudostateKind: PseudostateKind.Initial })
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
