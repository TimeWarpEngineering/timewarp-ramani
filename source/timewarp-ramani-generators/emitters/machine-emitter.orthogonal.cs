#region Purpose
// Emits the generated half of a machine that has an orthogonal state: one active state per
// region, one run-to-completion step that offers each signal to every active region, and completion
// once every region of a composite is final.
#endregion
#region Design
// Selected by MachineModel.HasOrthogonalStates; every other machine keeps the code of machine-emitter.cs
// (and its definition hash). The two paths share the constants, the signal ids, SignalsHandledIn, the
// state name tables and the behavior methods; the configuration, dispatch and pump below are separate,
// because the single-leaf `State` field the other path is built on cannot hold two active regions.
//
// Active configuration (UML 2.5.1 14.2.3.4.4: one active direct substate per active region). Regions
// get dense ids at emit time: 0 is the top region, then each composite state's regions in declaration
// order. `ActiveIn[region]` holds the region's active state, or null when the region is not active.
// Entering a state sets its region's slot; exiting clears it after the exit behavior, so a behavior that
// throws leaves the state still active (14.2.3.4.6). A state is active exactly when it is its region's
// slot (IsActive). Configuration lists the active states depth first, outermost first, regions in
// declaration order (the order MachineConfiguration's 060-005 Design reserved for 060-010), and Restore
// reads the same order back.
//
// Not generated here (SM026 stops the machine first): history, choice and junction, doActivity and fault
// rows, submachine states, entry and exit points, and use as a submachine.
// Public surface: MachineName, DefinitionHash, IsStarted, IsCompleted (a FinalState of the top region),
// ActiveStates, IsActive(state), MachineConfiguration, MachineStepObserver, Deferred (when the machine
// defers), Start, Send, Restore(snapshot), SignalsHandledIn and the OnUnhandled hook, which receives the
// active leaves. There is no `State` property (no single active state) and no Restore(state): a
// configuration needs a state per region, so it is restored from a MachineSnapshot.
//
// Partial files: tables, pump, invariants, dispatch, fire and enter-exit are emitted by
// machine-emitter.orthogonal-<concern>.cs, each holding its part of this Design.
//
// EmitOrthogonalRestore:
// The configuration is read depth first: a state of the region, then each of its regions in order.
//
// OrthogonalLayout:
// Emit-time view of the machine's regions: dense region ids and the exit root of each transition.
//
// ExitRoot:
// The outermost state an external transition exits: its source's ancestor below the least common ancestor.
//
// LocalRegionId:
// The region of a local transition's source that holds its target.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalBody(Writer writer, MachineModel machineModel)
  {
    StateModel[] states = machineModel.StatesEquatableArray.ToArray();
    TriggerModel[] triggers = machineModel.TriggersEquatableArray.ToArray();
    TransitionModel[] transitions = machineModel.TransitionsEquatableArray.ToArray();
    string state = machineModel.StateTypeName;
    string context = machineModel.ContextTypeName;
    string nameText = InLiteral(machineModel.MachineName);
    OrthogonalLayout orthogonalLayout = new(machineModel);
    EmitConstants(writer, machineModel, states, triggers, transitions);

    writer.Line($"private const int RegionCount = {orthogonalLayout.RegionCount.ToString(System.Globalization.CultureInfo.InvariantCulture)};");
    writer.Line("private static readonly int[] NoRegions = global::System.Array.Empty<int>();");
    foreach (StateModel compositeStateModel in states.Where(static stateModel => stateModel.IsComposite))
    {
      writer.Line($"private static readonly int[] {compositeStateModel.Name}Regions = new int[] {{ {string.Join(", ", orthogonalLayout.RegionIdsOf(compositeStateModel))} }};");
    }

    writer.Blank();
    writer.Line($"private readonly record struct PooledSignal({SignalType} Signal, bool ReturnsStep);");
    writer.Line("private readonly global::System.Collections.Generic.LinkedList<PooledSignal> EventPool = new();");
    writer.Line($"private readonly {state}?[] ActiveIn = new {state}?[RegionCount];");
    writer.Line($"private {context} MachineContext = default!;");
    writer.Line("private bool IsInStep;");
    if (machineModel.HasDeferrals)
    {
      writer.Line($"private readonly global::System.Collections.Generic.LinkedList<{SignalType}> DeferredPool = new();");
      writer.Line("private int ReleasedCount;");
      writer.Line($"private {SignalType}? ReleasedInFlight;");
      writer.Line("private bool IsReleasePending;");
    }

    if (machineModel.HasCompletions)
    {
      writer.Line($"private readonly global::System.Collections.Generic.Queue<{state}> CompletionPool = new();");
    }

    if (machineModel.HasInvariants)
    {
      writer.Line("private readonly global::System.Collections.Generic.List<global::TimeWarp.Ramani.InvariantViolated> StepViolations = new();");
      writer.Line($"private readonly global::System.Collections.Generic.List<(global::TimeWarp.Ramani.InvariantViolated Violation, {state} State)> PendingEntryViolations = new();");
      writer.Line("private bool HasEnteredState;");
    }

    writer.Blank();
    writer.Line("/// <summary>Gets a value indicating whether Start or Restore has run.</summary>");
    writer.Line("public bool IsStarted { get; private set; }");
    writer.Blank();
    string[] finals = states.Where(static stateModel => stateModel.IsFinal && stateModel.Parent is null).Select(stateModel => $"{state}.{stateModel.Name}").ToArray();
    writer.Line("/// <summary>Gets a value indicating whether a final state of the top region is active, so the machine has completed (UML 2.5.1 14.2.3.6).</summary>");
    writer.Line(finals.Length == 0
      ? "public bool IsCompleted => false;"
      : $"public bool IsCompleted => IsStarted && ActiveIn[0] is {string.Join(" or ", finals)};");
    writer.Blank();
    writer.Line("/// <summary>Gets the active states, outermost first, the regions of an orthogonal state in declaration order (UML 2.5.1 14.2.3.4.4).</summary>");
    writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{state}> ActiveStates => ActiveStateList();");
    writer.Blank();
    if (machineModel.HasDeferrals)
    {
      writer.Line("/// <summary>Gets the deferred signals, oldest first (UML 2.5.1 14.2.3.4.4 Deferred Events).</summary>");
      writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{SignalType}> Deferred => DeferredSnapshot();");
      writer.Blank();
    }

    writer.Line("/// <summary>Gets or sets the observer told about each completed run-to-completion step (060-005).</summary>");
    writer.Line("public global::TimeWarp.Ramani.IMachineStepObserver? MachineStepObserver { get; set; }");
    writer.Blank();
    writer.Line("/// <summary>Gets the active state configuration, every region's states included; empty before Start or Restore (UML 2.5.1 14.2.3.1).</summary>");
    writer.Line($"public {ConfigurationType} MachineConfiguration => IsStarted ? new {ConfigurationType}(ActiveStateNames()) : {ConfigurationType}.EmptyMachineConfiguration;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.Name => MachineName;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.DefinitionHash => DefinitionHash;");
    writer.Blank();

    EmitOrthogonalStart(writer, machineModel, orthogonalLayout, context);
    EmitOrthogonalRestore(writer, machineModel, context, state, nameText);
    EmitStateNames(writer, states, state, nameText);
    EmitOrthogonalTables(writer, machineModel, orthogonalLayout, state, nameText);
    EmitOrthogonalPump(writer, machineModel, state, nameText);
    EmitOrthogonalDispatch(writer, machineModel, orthogonalLayout, transitions, triggers, state, nameText);
    EmitSignalIds(writer, triggers);
    EmitOrthogonalSelects(writer, machineModel, transitions, triggers, state, nameText);
    EmitOrthogonalFireRows(writer, machineModel, orthogonalLayout, transitions, triggers, state);
    foreach (StateModel stateModel in states)
    {
      EmitOrthogonalEnter(writer, machineModel, orthogonalLayout, stateModel, state);
      EmitOrthogonalExit(writer, orthogonalLayout, stateModel);
    }

    EmitOrthogonalEntries(writer, orthogonalLayout, states, state, nameText);
    EmitBehaviorMethods(writer, machineModel, states, transitions, triggers, context);
  }

  private static void EmitOrthogonalStart(Writer writer, MachineModel machineModel, OrthogonalLayout orthogonalLayout, string context)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and runs the initial transition: the initial state is entered and, when it is");
    writer.Line("/// composite, every one of its regions by its own initial transition (UML 2.5.1 14.2.3.9.1, 14.2.3.4.5).");
    writer.Line("/// Signals sent meanwhile are dispatched after.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line($"public void Start({context} context)");
    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("MachineContext = context;");
    writer.Line("IsStarted = true;");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("BeginTransitions();");
    EmitInitialRow(writer, machineModel.InitialState!);
    writer.Line($"Enter_{machineModel.InitialState}();");
    if (orthogonalLayout[machineModel.InitialState!].IsComposite)
    {
      writer.Line($"EnterInitial_{machineModel.InitialState}();");
    }

    writer.Line("SettleStepEnd();");
    writer.Line($"NotifyStep(null, {OutcomeType}.Started);");
    writer.Line("DispatchEventPool();");
    writer.Close();
    EmitAbortFinally(writer, machineModel.HasInvariants ? "if (!HasEnteredState)" : null);
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalRestore(Writer writer, MachineModel machineModel, string context, string state, string nameText)
  {
    const string NotValid = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and restores a stored configuration without running any entry, exit or");
    writer.Line("/// effect behavior: the restored states were already active, they are not entered again (UML 2.5.1 14.2.3.4.5).");
    writer.Line("/// The configuration names one state per active region, outermost first, regions in declaration order.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"snapshot\">The stored definition hash and configuration.</param>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line("/// <exception cref=\"global::TimeWarp.Ramani.MachineDefinitionChangedException\">The snapshot was taken under another definition.</exception>");
    writer.Line($"/// <exception cref=\"{NotValid}\">The configuration is not valid for this definition.</exception>");
    writer.Line($"public void Restore(global::TimeWarp.Ramani.MachineSnapshot snapshot, {context} context)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(snapshot);");
    writer.Line("ThrowIfStarted();");
    writer.Line("if (!string.Equals(snapshot.DefinitionHash, DefinitionHash, global::System.StringComparison.Ordinal))");
    writer.Open();
    writer.Line("throw new global::TimeWarp.Ramani.MachineDefinitionChangedException(MachineName, snapshot.DefinitionHash, DefinitionHash);");
    writer.Close();
    writer.Blank();
    EmitRestoreDeferredChecks(writer, machineModel, nameText);
    writer.Line($"{ConfigurationType} configuration = snapshot.MachineConfiguration;");
    writer.Line("if (configuration.History.Count != 0)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the machine has no history pseudostate\");");
    writer.Close();
    writer.Blank();
    writer.Line("if (configuration.Submachines is not null)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"the machine has no submachine state\");");
    writer.Close();
    writer.Blank();
    writer.Line($"{state}?[] restored = new {state}?[RegionCount];");
    writer.Line("int index = 0;");
    writer.Line("RestoreRegion(0, configuration, ref index, restored);");
    writer.Line("if (index != configuration.ActiveStates.Count)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + configuration.ActiveStates[index] + \"' is not in an active region of machine '{nameText}'\");");
    writer.Close();
    writer.Blank();
    writer.Line("MachineContext = context;");
    writer.Line("global::System.Array.Copy(restored, ActiveIn, RegionCount);");
    EmitRestoreDeferred(writer, machineModel);
    writer.Line("IsStarted = true;");
    writer.Close();
    writer.Blank();

    writer.Line($"private static void RestoreRegion(int region, {ConfigurationType} configuration, ref int index, {state}?[] restored)");
    writer.Open();
    writer.Line("if (index == configuration.ActiveStates.Count)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, RegionNameOf(region) + \" has no active state\");");
    writer.Close();
    writer.Blank();
    writer.Line("string name = configuration.ActiveStates[index++];");
    writer.Line($"if (!TryStateOf(name, out {state} active) || RegionOf(active) != region)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, configuration, \"'\" + name + \"' is not a state of \" + RegionNameOf(region));");
    writer.Close();
    writer.Blank();
    writer.Line("restored[region] = active;");
    writer.Line("foreach (int owned in RegionsOf(active))");
    writer.Open();
    writer.Line("RestoreRegion(owned, configuration, ref index, restored);");
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private sealed class OrthogonalLayout
  {
    private readonly Dictionary<string, StateModel> ByName;
    private readonly Dictionary<(string Owner, int Index), int> RegionIds = [];

    public OrthogonalLayout(MachineModel machineModel)
    {
      MachineHierarchy = new MachineHierarchy(machineModel);
      ByName = machineModel.StatesEquatableArray.ToDictionary(static stateModel => stateModel.Name, StringComparer.Ordinal);
      int next = 1;
      foreach (StateModel stateModel in machineModel.StatesEquatableArray)
      {
        for (int index = 0; index < stateModel.RegionCount; index++)
        {
          RegionIds[(stateModel.Name, index)] = next++;
        }
      }

      RegionCount = next;
    }

    public MachineHierarchy MachineHierarchy { get; }

    public int RegionCount { get; }

    public StateModel this[string name] => ByName[name];

    public int RegionIdOf(StateModel stateModel) => stateModel.Parent is string parent ? RegionIds[(parent, stateModel.RegionIndex)] : 0;

    public int[] RegionIdsOf(StateModel stateModel) => Enumerable.Range(0, stateModel.RegionCount).Select(index => RegionIds[(stateModel.Name, index)]).ToArray();

    public string ExitRoot(TransitionModel rowTransitionModel) => MachineHierarchy.ExitPath(rowTransitionModel.Source, MachineHierarchy.Lca(rowTransitionModel)).Last();

    public int LocalRegionId(TransitionModel rowTransitionModel) => RegionIds[(rowTransitionModel.Source, ByName[MachineHierarchy.ChildOn(rowTransitionModel.Source, rowTransitionModel.Target)].RegionIndex)];
  }
}
