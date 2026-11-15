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
#endregion

namespace TimeWarp.Ramani;

/// <summary>
/// Collects observed steps of one machine and reports which declared transitions and refusals they
/// exercised (task 027).
/// </summary>
public sealed partial class TraceCoverage
{
  private readonly Lock Gate = new();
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

  /// <summary>
  /// Creates a collector for a built machine definition.
  /// </summary>
  /// <param name="definition">The machine's definition, from its <c>Definition()</c> chain.</param>
  /// <param name="submachines">
  /// The definitions of the machines its submachine states refer to, by generated machine type. Optional: with
  /// them, a step a submachine takes credits the one via-exit transition it left by; without them such a step
  /// is ambiguous whenever more than one exit fits.
  /// </param>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
  public TraceCoverage(StateMachineDefinition definition, IReadOnlyDictionary<Type, StateMachineDefinition>? submachines = null)
  {
    ArgumentNullException.ThrowIfNull(definition);
    Definition = definition;
    foreach (KeyValuePair<Type, StateMachineDefinition> submachine in submachines ?? new Dictionary<Type, StateMachineDefinition>())
    {
      // One level: a submachine's own submachine states keep every exit as a possible explanation.
      Children.Add(submachine.Key, new TraceCoverage(submachine.Value));
    }

    foreach (Region region in definition.Regions)
    {
      Index(region);
    }

    if (definition.RefuseOthers is not null)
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

  /// <summary>
  /// Gets the definition this collector reports on.
  /// </summary>
  public StateMachineDefinition Definition { get; }

  /// <summary>
  /// Gets the declared transitions this collector counts: every transition except a region's initial
  /// transition, in declaration order.
  /// </summary>
  public IReadOnlyList<Transition> DeclaredTransitions => Items;

  /// <summary>
  /// Gets the declared refusals this collector counts, in declaration order.
  /// </summary>
  public IReadOnlyList<DeclaredRefusal> DeclaredRefusals => RefusalItems;

  /// <summary>
  /// Attaches the collector to a machine, in front of the observer it already has. Attach before
  /// <c>Start</c>, or after <c>Restore</c>: the machine's configuration now is the configuration before
  /// its next step.
  /// </summary>
  /// <typeparam name="TContext">The machine's context type.</typeparam>
  /// <param name="machine">A generated machine of this definition.</param>
  /// <returns>The observer now set on the machine.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="machine"/> is null.</exception>
  /// <exception cref="ArgumentException">Thrown when the machine is not a machine of this definition.</exception>
  public IMachineStepObserver Observe<TContext>(IRestorableMachine<TContext> machine)
  {
    ArgumentNullException.ThrowIfNull(machine);
    if (!string.Equals(machine.Name, Definition.Name, StringComparison.Ordinal))
    {
      throw new ArgumentException($"Machine '{machine.Name}' is not machine '{Definition.Name}', which this coverage reports on.", nameof(machine));
    }

    Tracker tracker = new(this, machine.Configuration, machine.StepObserver);
    machine.StepObserver = tracker;
    return tracker;
  }

  /// <summary>
  /// Records one observed step.
  /// </summary>
  /// <param name="before">The active configuration before the step (<see cref="MachineConfiguration.Empty"/> for Start).</param>
  /// <param name="step">The step.</param>
  /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
  public void Record(MachineConfiguration before, MachineStep step)
  {
    ArgumentNullException.ThrowIfNull(before);
    ArgumentNullException.ThrowIfNull(step);
    lock (Gate)
    {
      StepCount++;
      Explain(before, step);
    }
  }

  /// <summary>
  /// Returns what the observed steps left unexercised and which of them no declaration explains.
  /// </summary>
  /// <returns>The report.</returns>
  public TraceCoverageReport Report()
  {
    lock (Gate)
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
      foreach (DeclaredRefusal refusal in RefusalItems)
      {
        if (!ExercisedRefusals.Contains(refusal))
        {
          refusals.Add(refusal);
        }
      }

      return new TraceCoverageReport(Definition.Name, StepCount, Items.Count, RefusalItems.Count, transitions, unproven, refusals, [.. Unmatched], [.. Ambiguous], Describe);
    }
  }

  /// <summary>
  /// Describes a declared transition as one line: <c>Claimed --MoveInProgress--> InProgress</c>, with
  /// <c>[guard]</c> or <c>[else]</c> after a guarded trigger and <c>#2</c> after a repeated line.
  /// </summary>
  /// <param name="transition">A transition of this definition.</param>
  /// <returns>The description.</returns>
  /// <exception cref="ArgumentNullException">Thrown when <paramref name="transition"/> is null.</exception>
  public string Describe(Transition transition)
  {
    ArgumentNullException.ThrowIfNull(transition);
    return Labels.TryGetValue(transition, out string? label) ? label : Label(transition);
  }

  private void Index(Region region)
  {
    foreach (Transition transition in region.Transitions)
    {
      if (!OutgoingBy.TryGetValue(transition.Source, out List<Transition>? outgoing))
      {
        outgoing = [];
        OutgoingBy.Add(transition.Source, outgoing);
      }

      outgoing.Add(transition);
      if (transition.Source is not Pseudostate { Kind: PseudostateKind.Initial })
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
      foreach (StateRefusal refusal in state.Refusals)
      {
        RefusalItems.Add(new DeclaredRefusal(state, refusal.Trigger.SignalType));
      }

      if (state.RefuseOthers is not null)
      {
        RefusalItems.Add(new DeclaredRefusal(state, SignalType: null));
      }

      foreach (Region owned in state.Regions)
      {
        Index(owned);
      }
    }
  }

  private static string Label(Transition transition)
  {
    string trigger = transition switch
    {
      { Source: ConnectionPointReference exit } => $"via exit {exit.Name}",
      { FaultType: Type fault } => $"fault {fault.Name}",
      { Triggers.Count: > 0 } => string.Join("|", transition.Triggers.Select(static trigger => trigger.Name)),
      { Source: State } => "completion",
      _ => string.Empty,
    };
    string guard = transition.Guard switch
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
    string target = transition.Kind == TransitionKind.Internal ? "(internal)" : VertexLabel(transition.Target);
    return $"{VertexLabel(transition.Source)} {arrow} {target}";
  }

  private static string VertexLabel(Vertex vertex) => vertex switch
  {
    ConnectionPointReference reference => $"{reference.Owner.Name}.{reference.Name}",
    Pseudostate { Kind: PseudostateKind.ShallowHistory } history => $"{history.Container?.State?.Name}.H",
    Pseudostate { Kind: PseudostateKind.DeepHistory } history => $"{history.Container?.State?.Name}.H*",
    Pseudostate { Kind: PseudostateKind.Initial } initial => $"{initial.Container?.State?.Name ?? "machine"}.initial",
    _ => vertex.Name ?? "?",
  };

  private sealed class Tracker : IMachineStepObserver
  {
    private readonly TraceCoverage Coverage;
    private readonly IMachineStepObserver? Next;
    private MachineConfiguration Before;

    public Tracker(TraceCoverage coverage, MachineConfiguration before, IMachineStepObserver? next)
    {
      Coverage = coverage;
      Before = before;
      Next = next;
    }

    public void OnStep(MachineStep step)
    {
      Next?.OnStep(step);
      Coverage.Record(Before, step);
      Before = step.Configuration;
    }
  }
}
