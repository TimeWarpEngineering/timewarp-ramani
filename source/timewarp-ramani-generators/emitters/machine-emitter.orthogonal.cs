#region Purpose
// Emits the generated half of a machine that has an orthogonal state (060-010): one active state per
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
// Entry and exit (14.2.3.4.5, 14.2.3.4.6). Enter_X sets the slot and runs the entry behavior;
// EnterInitial_X enters every region of a composite through its initial transition, in declaration
// order. A transition into a substate of one region of an orthogonal state enters the other regions by
// their initial transitions (14.2.3.4.5 "the other orthogonal Regions are entered by default"); the
// path's region is entered at its place in declaration order. Exit_X exits its regions first, in
// reverse declaration order (the mirror of entry; 14.2.3.4.6 leaves the order between regions open),
// then runs its exit behavior. Each transition exits one state, the outermost state it leaves (its
// exit root: the source's ancestor in the least common ancestor region), so every active state below
// it, in every region, is exited by the same call.
//
// Dispatch (14.2.3.9.4 "Firing priorities", "Transition selection algorithm"; 14.2.3.9.1). One signal is
// one step. Plan walks the active leaves in configuration order (one per active region chain); from each
// leaf it climbs the ancestors and takes the first state with an enabled transition (guards only, no
// behavior), so each region contributes at most one transition and a substate's transition shadows its
// containers' on that walk. Shared ancestors reached from several leaves count once. Then:
// - Conflicts. Two selected transitions conflict when the sets of states they exit intersect (14.2.3.9.4).
//   An internal transition exits nothing; it conflicts with a transition that exits its source (the
//   spec's wording). Of two conflicting transitions, the one whose source is inside the other's source
//   fires (the spec's priority rule). Two conflicting transitions with unrelated sources have no
//   priority in UML; Ramani throws before any behavior runs, the same fail-fast rule 060-004 applies to
//   overlapping guards of one state (StateMachineBuilder Design). Rejected: firing the first in region
//   order (a hidden priority the diagram does not show), and firing both (the configuration would not
//   be well formed, the reason 14.2.3.9.4 gives for the rule).
// - Firing order. The remaining transitions fire one after the other, in configuration order (the
//   order of their regions). UML leaves the order open; a fixed order makes a step reproducible from
//   the journal. Non-conflicting transitions exit and enter disjoint parts of the configuration, so
//   one cannot deactivate another's source (checked anyway, IsActive, before each).
// - Deferral (14.2.3.4.4). A walk that reaches a state deferring the signal before an enabled
//   transition holds the signal there and stops. A selected transition whose source contains a
//   holding state is dropped: a container's transition never fires while an inner state defers the
//   signal (060-007's rule). If any transition is left it fires and the signal is consumed: a deferral
//   in one region does not stop another region from taking the signal (decision). Rejected: deferring
//   the whole signal (a region could hold every other region's events back; 14.2.3.9.4 lets one
//   transition per region fire) and consuming it in one region while keeping a copy deferred for
//   another (one occurrence would be dispatched twice). With nothing left, the signal is deferred when
//   a region holds it, else discarded (OnUnhandled with the active leaves).
// - Release. The step compares the whole configuration (every region slot) before and after; any change
//   in any region releases the deferred queue, as 060-007 does for a single region.
//
// Completion (14.2.3.8.3 with 14.2.3.6). A simple state with completion rows queues its completion
// event after its entry behavior. Entering a FinalState queues the parent's completion event only when
// every region of the parent then holds a FinalState (the parent "completes when all its orthogonal
// Regions have reached a FinalState"). Completion events run before the step is reported, as in 060-007.
//
// Invariants (060-007 policy, over the whole configuration). The checks at the start and at the end of a
// step visit every active state of every region, outermost first, regions in declaration order. A state
// whose invariant fails on entry is not entered, and nothing below it in that compound transition is
// (IsEntryBlocked); unlike the single-region pump, states of the other regions keep being entered, so
// the configuration stays one state per region. Refused entries queue in order (PendingEntryViolations)
// and are handled by the refused state's own `.OnViolation()` rows; one whose container left the
// configuration meanwhile (an earlier handler exited it) is dropped as moot.
//
// Not generated here (SM026 stops the machine first): history, choice and junction, doActivity and fault
// rows, submachine states, entry and exit points, and use as a submachine.
// Public surface: MachineName, DefinitionHash, IsStarted, IsCompleted (a FinalState of the top region),
// ActiveStates, IsActive(state), Configuration, StepObserver, Deferred (when the machine defers), Start,
// Send, Restore(snapshot), SignalsHandledIn and the OnUnhandled hook, which receives the active leaves.
// There is no `State` property (no single active state) and no Restore(state): a configuration needs a
// state per region, so it is restored from a MachineSnapshot.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitOrthogonalBody(Writer writer, MachineModel model)
  {
    StateModel[] states = model.States.ToArray();
    TriggerModel[] triggers = model.Triggers.ToArray();
    TransitionModel[] transitions = model.Transitions.ToArray();
    string state = model.StateTypeName;
    string context = model.ContextTypeName;
    string nameText = InLiteral(model.MachineName);
    OrthogonalLayout layout = new(model);
    EmitConstants(writer, model, states, triggers, transitions);

    writer.Line($"private const int RegionCount = {layout.RegionCount.ToString(System.Globalization.CultureInfo.InvariantCulture)};");
    writer.Line("private static readonly int[] NoRegions = global::System.Array.Empty<int>();");
    foreach (StateModel composite in states.Where(static s => s.IsComposite))
    {
      writer.Line($"private static readonly int[] {composite.Name}Regions = new int[] {{ {string.Join(", ", layout.RegionIdsOf(composite))} }};");
    }

    writer.Blank();
    writer.Line($"private readonly global::System.Collections.Generic.LinkedList<{SignalType}> EventPool = new();");
    writer.Line($"private readonly {state}?[] ActiveIn = new {state}?[RegionCount];");
    writer.Line($"private {context} MachineContext = default!;");
    writer.Line("private bool IsInStep;");
    if (model.HasDeferrals)
    {
      writer.Line($"private readonly global::System.Collections.Generic.LinkedList<{SignalType}> DeferredPool = new();");
      writer.Line("private int ReleasedCount;");
      writer.Line($"private {SignalType}? ReleasedInFlight;");
      writer.Line("private bool IsReleasePending;");
    }

    if (model.HasCompletions)
    {
      writer.Line($"private readonly global::System.Collections.Generic.Queue<{state}> CompletionPool = new();");
    }

    if (model.HasInvariants)
    {
      writer.Line("private readonly global::System.Collections.Generic.List<global::TimeWarp.Ramani.InvariantViolated> StepViolations = new();");
      writer.Line($"private readonly global::System.Collections.Generic.List<(global::TimeWarp.Ramani.InvariantViolated Violation, {state} State)> PendingEntryViolations = new();");
      writer.Line("private bool HasEnteredState;");
    }

    writer.Blank();
    writer.Line("/// <summary>Gets a value indicating whether Start or Restore has run.</summary>");
    writer.Line("public bool IsStarted { get; private set; }");
    writer.Blank();
    string[] finals = states.Where(static s => s.IsFinal && s.Parent is null).Select(s => $"{state}.{s.Name}").ToArray();
    writer.Line("/// <summary>Gets a value indicating whether a final state of the top region is active, so the machine has completed (UML 2.5.1 14.2.3.6).</summary>");
    writer.Line(finals.Length == 0
      ? "public bool IsCompleted => false;"
      : $"public bool IsCompleted => IsStarted && ActiveIn[0] is {string.Join(" or ", finals)};");
    writer.Blank();
    writer.Line("/// <summary>Gets the active states, outermost first, the regions of an orthogonal state in declaration order (UML 2.5.1 14.2.3.4.4).</summary>");
    writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{state}> ActiveStates => ActiveStateList();");
    writer.Blank();
    if (model.HasDeferrals)
    {
      writer.Line("/// <summary>Gets the deferred signals, oldest first (UML 2.5.1 14.2.3.4.4 Deferred Events).</summary>");
      writer.Line($"public global::System.Collections.Generic.IReadOnlyList<{SignalType}> Deferred => DeferredSnapshot();");
      writer.Blank();
    }

    writer.Line("/// <summary>Gets or sets the observer told about each completed run-to-completion step (060-005).</summary>");
    writer.Line("public global::TimeWarp.Ramani.IMachineStepObserver? StepObserver { get; set; }");
    writer.Blank();
    writer.Line("/// <summary>Gets the active state configuration, every region's states included; empty before Start or Restore (UML 2.5.1 14.2.3.1).</summary>");
    writer.Line($"public {ConfigurationType} Configuration => IsStarted ? new {ConfigurationType}(ActiveStateNames()) : {ConfigurationType}.Empty;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.Name => MachineName;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.DefinitionHash => DefinitionHash;");
    writer.Blank();

    EmitOrthogonalStart(writer, model, layout, context);
    EmitOrthogonalRestore(writer, model, context, state, nameText);
    EmitStateNames(writer, states, state, nameText);
    EmitOrthogonalTables(writer, model, layout, state, nameText);
    EmitOrthogonalPump(writer, model, state, nameText);
    EmitOrthogonalDispatch(writer, model, layout, transitions, triggers, state, nameText);
    EmitSignalIds(writer, triggers);
    EmitOrthogonalSelects(writer, model, transitions, triggers, state, nameText);
    EmitOrthogonalFireRows(writer, model, layout, transitions, triggers, state);
    foreach (StateModel s in states)
    {
      EmitOrthogonalEnter(writer, model, layout, s, state);
      EmitOrthogonalExit(writer, layout, s);
    }

    EmitOrthogonalEntries(writer, layout, states, state, nameText);
    EmitBehaviorMethods(writer, model, states, transitions, triggers, context);
  }

  private static void EmitOrthogonalStart(Writer writer, MachineModel model, OrthogonalLayout layout, string context)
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
    if (model.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line($"Enter_{model.InitialState}();");
    if (layout[model.InitialState!].IsComposite)
    {
      writer.Line($"EnterInitial_{model.InitialState}();");
    }

    writer.Line("SettleStepEnd();");
    writer.Line($"NotifyStep(null, {OutcomeType}.Started);");
    writer.Line("DispatchEventPool();");
    writer.Close();
    EmitAbortFinally(writer, model.HasInvariants ? "if (!HasEnteredState)" : null);
    writer.Close();
    writer.Blank();
  }

  // The configuration is read depth first: a state of the region, then each of its regions in order.
  private static void EmitOrthogonalRestore(Writer writer, MachineModel model, string context, string state, string nameText)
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
    EmitRestoreDeferredChecks(writer, model, nameText);
    writer.Line($"{ConfigurationType} configuration = snapshot.Configuration;");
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
    EmitRestoreDeferred(writer, model);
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

  // The parent table, the region tables and the configuration readers built on them.
  private static void EmitOrthogonalTables(Writer writer, MachineModel model, OrthogonalLayout layout, string state, string nameText)
  {
    StateModel[] states = model.States.ToArray();
    writer.Line("// Parent table: the composite state whose region owns each state; null in the top region.");
    writer.Line($"private static {state}? ParentOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<string, StateModel> children in states.Where(static s => s.Parent is not null).GroupBy(static s => s.Parent!))
    {
      writer.Line($"{string.Join(" or ", children.Select(s => $"{state}.{s.Name}"))} => {state}.{children.Key},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();

    writer.Line("// Region table: the id of the region that owns each state (0 is the top region).");
    writer.Line($"private static int RegionOf({state} state) => state switch");
    writer.Open();
    foreach (IGrouping<int, StateModel> region in states.GroupBy(layout.RegionIdOf).OrderBy(static region => region.Key))
    {
      writer.Line($"{string.Join(" or ", region.Select(s => $"{state}.{s.Name}"))} => {region.Key.ToString(System.Globalization.CultureInfo.InvariantCulture)},");
    }

    writer.Line($"_ => throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a state of machine '{nameText}'.\"),");
    writer.Close(";");
    writer.Blank();

    writer.Line("// The regions a composite state owns, in declaration order.");
    writer.Line($"private static int[] RegionsOf({state} state) => state switch");
    writer.Open();
    foreach (StateModel composite in states.Where(static s => s.IsComposite))
    {
      writer.Line($"{state}.{composite.Name} => {composite.Name}Regions,");
    }

    writer.Line("_ => NoRegions,");
    writer.Close(";");
    writer.Blank();

    writer.Line("private static string RegionNameOf(int region) => region switch");
    writer.Open();
    writer.Line("0 => \"the top region\",");
    foreach (StateModel composite in states.Where(static s => s.IsComposite))
    {
      int[] ids = layout.RegionIdsOf(composite);
      for (int index = 0; index < ids.Length; index++)
      {
        string text = composite.Regions.Length > 0
          ? $"region '{InLiteral(composite.RegionName(index))}' of '{composite.Name}'"
          : $"the region of '{composite.Name}'";
        writer.Line($"{ids[index].ToString(System.Globalization.CultureInfo.InvariantCulture)} => \"{text}\",");
      }
    }

    writer.Line("_ => \"an unknown region\",");
    writer.Close(";");
    writer.Blank();

    writer.Line("// True when state is a proper descendant of ancestor.");
    writer.Line($"private static bool IsInside({state} state, {state} ancestor)");
    writer.Open();
    writer.Line($"for ({state}? level = ParentOf(state); level is {state} current; level = ParentOf(current))");
    writer.Open();
    writer.Line("if (current == ancestor)");
    writer.Open();
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>Returns whether <paramref name=\"state\"/> is active: its region is active and it is that region's active state.</summary>");
    writer.Line("/// <param name=\"state\">A state of this machine.</param>");
    writer.Line("/// <returns>True when the state is in the active configuration.</returns>");
    writer.Line($"public bool IsActive({state} state) => ActiveIn[RegionOf(state)] is {state} active && active == state;");
    writer.Blank();

    writer.Line("// The active states, depth first: a region's state, then each of its regions in declaration order.");
    writer.Line($"private {state}[] ActiveStateList()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{state}> active = new();");
    writer.Line("CollectActive(0, active);");
    writer.Line("return active.ToArray();");
    writer.Close();
    writer.Blank();
    writer.Line($"private void CollectActive(int region, global::System.Collections.Generic.List<{state}> active)");
    writer.Open();
    writer.Line($"if (ActiveIn[region] is {state} state)");
    writer.Open();
    writer.Line("active.Add(state);");
    writer.Line("foreach (int owned in RegionsOf(state))");
    writer.Open();
    writer.Line("CollectActive(owned, active);");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("private string[] ActiveStateNames()");
    writer.Open();
    writer.Line($"{state}[] active = ActiveStateList();");
    writer.Line("string[] names = new string[active.Length];");
    writer.Line("for (int i = 0; i < active.Length; i++)");
    writer.Open();
    writer.Line("names[i] = StateNameOf(active[i]);");
    writer.Close();
    writer.Blank();
    writer.Line("return names;");
    writer.Close();
    writer.Blank();

    writer.Line("// The innermost active states, one per active region chain, in configuration order.");
    writer.Line($"private {state}[] ActiveLeaves()");
    writer.Open();
    writer.Line($"global::System.Collections.Generic.List<{state}> leaves = new();");
    writer.Line("CollectLeaves(0, leaves);");
    writer.Line("return leaves.ToArray();");
    writer.Close();
    writer.Blank();
    writer.Line($"private void CollectLeaves(int region, global::System.Collections.Generic.List<{state}> leaves)");
    writer.Open();
    writer.Line($"if (ActiveIn[region] is not {state} state)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("int[] owned = RegionsOf(state);");
    writer.Line("if (owned.Length == 0)");
    writer.Open();
    writer.Line("leaves.Add(state);");
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("foreach (int inner in owned)");
    writer.Open();
    writer.Line("CollectLeaves(inner, leaves);");
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  // Send, the step and the pump: deferral, completion events and invariants, each emitted only when used.
  private static void EmitOrthogonalPump(Writer writer, MachineModel model, string state, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). The signal is offered to every active region in one step");
    writer.Line("/// (14.2.3.9.4). A signal that enables no transition is deferred when an active state defers it,");
    writer.Line("/// otherwise discarded and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line($"public void Send({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
    writer.Line("EventPool.AddLast(signal);");
    writer.Line("if (IsInStep)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("DispatchEventPool();");
    writer.Close();
    EmitAbortFinally(writer);
    writer.Close();
    writer.Blank();

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("private void DispatchEventPool()");
    writer.Open();
    writer.Line("while (true)");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("if (IsReleasePending)");
      writer.Open();
      writer.Line("IsReleasePending = false;");
      writer.Line("ReleaseDeferred();");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (EventPool.Count == 0)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line($"{SignalType} signal = EventPool.First!.Value;");
    writer.Line("EventPool.RemoveFirst();");
    if (model.HasDeferrals)
    {
      writer.Line("bool isReleased = ReleasedCount > 0;");
      writer.Line("if (isReleased)");
      writer.Open();
      writer.Line("ReleasedCount--;");
      writer.Line("ReleasedInFlight = signal;");
      writer.Close();
      writer.Blank();
      writer.Line("Step(signal, isReleased);");
    }
    else
    {
      writer.Line("Step(signal);");
    }

    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// One run-to-completion step: the signal is offered to every active region, then completion events and");
    writer.Line("// invariants are settled before the step is reported.");
    writer.Line(model.HasDeferrals ? $"private void Step({SignalType} signal, bool isReleased)" : $"private void Step({SignalType} signal)");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("// A full deferred queue refuses the signal before any behavior runs (MachineLimits).");
      writer.Line($"if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity && WouldDefer(signal, out {state} deferring))");
      writer.Open();
      writer.Line("throw DeferredQueueFull(signal, deferring);");
      writer.Close();
      writer.Blank();
      writer.Line($"{state}?[] before = ({state}?[])ActiveIn.Clone();");
    }

    if (model.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("SettleStepStart();");
    writer.Line($"{OutcomeType} outcome = Dispatch(signal);");
    if (model.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("SettleStepEnd();");
    if (model.HasDeferrals)
    {
      writer.Line("bool isChanged = !IsSameConfiguration(before);");
      string noViolations = model.HasInvariants ? " && StepViolations.Count == 0" : string.Empty;
      writer.Line($"if (isReleased && outcome == {OutcomeType}.Deferred && !isChanged{noViolations})");
      writer.Open();
      writer.Line("// A released signal deferred again: nothing changed, so no new step is reported.");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("NotifyStep(signal, outcome);");
    if (model.HasDeferrals)
    {
      writer.Line("if (isChanged && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("// The active configuration changed in some region: deferred signals go back to the front of the pool (14.2.3.4.4).");
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Close();
    writer.Blank();

    if (model.HasDeferrals)
    {
      writer.Line("// The whole configuration, every region slot, compared with the one before the step.");
      writer.Line($"private bool IsSameConfiguration({state}?[] before)");
      writer.Open();
      writer.Line("for (int region = 0; region < RegionCount; region++)");
      writer.Open();
      writer.Line("if (!global::System.Nullable.Equals(before[region], ActiveIn[region]))");
      writer.Open();
      writer.Line("return false;");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("return true;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"private void NotifyStep({SignalType}? signal, {OutcomeType} outcome)");
    writer.Open();
    writer.Line("if (StepObserver is null)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    List<string> initializers = [];
    if (model.HasDeferrals)
    {
      initializers.Add("Deferred = DeferredSnapshot()");
    }

    if (model.HasInvariants)
    {
      initializers.Add("Violations = StepViolations.ToArray()");
    }

    string init = initializers.Count == 0 ? string.Empty : $" {{ {string.Join(", ", initializers)} }}";
    writer.Line($"StepObserver.OnStep(new global::TimeWarp.Ramani.MachineStep(signal, outcome, Configuration){init});");
    writer.Close();
    writer.Blank();

    writer.Line("// A failed step: queued signals were sent from an aborted step and are dropped.");
    writer.Line("private void AbortStep()");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line($"if (ReleasedInFlight is {SignalType} inFlight)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(inFlight);");
      writer.Line("ReleasedInFlight = null;");
      writer.Close();
      writer.Blank();
      writer.Line("for (; ReleasedCount > 0; ReleasedCount--)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(EventPool.First!.Value);");
      writer.Line("EventPool.RemoveFirst();");
      writer.Close();
      writer.Blank();
      writer.Line("IsReleasePending = DeferredPool.Count > 0;");
    }

    writer.Line("EventPool.Clear();");
    if (model.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    if (model.HasInvariants)
    {
      writer.Line("PendingEntryViolations.Clear();");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// Start of a step: every active state's invariants, in every region, then completion events.");
    writer.Line("private void SettleStepStart()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
    }

    if (model.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    writer.Close();
    writer.Blank();
    writer.Line("// End of a step: refused entries, then completion events (dispatch priority, 14.2.3.8.3) with the");
    writer.Line("// invariants of the whole configuration after each, then those invariants once no completion is pending.");
    writer.Line("private void SettleStepEnd()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: true);");
    }

    if (model.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    if (model.HasInvariants)
    {
      writer.Line("ResolveViolations(isPendingOnly: false);");
    }

    if (model.HasCompletions)
    {
      writer.Line("RunCompletions();");
    }

    writer.Close();
    writer.Blank();

    if (model.HasCompletions)
    {
      writer.Line("// Completion events fire only completion transitions; with none enabled the event is discarded.");
      writer.Line("private void RunCompletions()");
      writer.Open();
      writer.Line("int fired = 0;");
      writer.Line("while (CompletionPool.Count > 0)");
      writer.Open();
      writer.Line($"{state} completed = CompletionPool.Dequeue();");
      writer.Line("if (!IsActive(completed))");
      writer.Open();
      writer.Line("continue;");
      writer.Close();
      writer.Blank();
      writer.Line("if (++fired > global::TimeWarp.Ramani.MachineLimits.CompletionStepLimit)");
      writer.Open();
      writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': completion transitions keep firing without reaching a stable configuration (UML 2.5.1 14.2.3.9.1).\");");
      writer.Close();
      writer.Blank();
      writer.Line("int row = SelectCompletion(completed);");
      writer.Line("if (row >= 0)");
      writer.Open();
      writer.Line("FireRow(row, null);");
      writer.Close();
      if (model.HasInvariants)
      {
        writer.Blank();
        writer.Line("ResolveViolations(isPendingOnly: false);");
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }

    if (model.HasInvariants)
    {
      EmitOrthogonalInvariants(writer, model, state, nameText);
    }

    if (model.HasDeferrals)
    {
      EmitOrthogonalDeferral(writer, model, state, nameText);
    }
  }

  private static void EmitOrthogonalInvariants(Writer writer, MachineModel model, string state, string nameText)
  {
    const string Violated = "global::TimeWarp.Ramani.InvariantViolated";
    writer.Line("// Handles invariant violations until every active state's invariants hold: a refused entry (the state was");
    writer.Line("// not entered), or the first active state of the configuration whose invariant fails. Unhandled, it throws.");
    writer.Line("private void ResolveViolations(bool isPendingOnly)");
    writer.Open();
    writer.Line("for (int handled = 0; ; handled++)");
    writer.Open();
    writer.Line($"{Violated}? violation = null;");
    writer.Line($"{state} violated = default;");
    writer.Line("bool isOnEntry = false;");
    writer.Line("while (violation is null && PendingEntryViolations.Count > 0)");
    writer.Open();
    writer.Line($"({Violated} pending, {state} refused) = PendingEntryViolations[0];");
    writer.Line("PendingEntryViolations.RemoveAt(0);");
    writer.Line("if (IsEntryStillPending(refused))");
    writer.Open();
    writer.Line("violation = pending;");
    writer.Line("violated = refused;");
    writer.Line("isOnEntry = true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("if (isPendingOnly)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("violation = FindActiveViolation(out violated);");
    writer.Line("if (violation is null)");
    writer.Open();
    writer.Line("return;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"if (handled > {model.States.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)})");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': violation transitions keep entering states whose invariants do not hold; the configuration does not settle.\");");
    writer.Close();
    writer.Blank();
    writer.Line("StepViolations.Add(violation);");
    writer.Line("if (!(isOnEntry ? DispatchViolationOnEntry(violated, violation) : DispatchViolation(violated, violation)))");
    writer.Open();
    writer.Line("throw new global::TimeWarp.Ramani.MachineInvariantViolatedException(MachineName, violation.State, violation.Invariant, isOnEntry);");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// A refused entry still matters while its container is active and its region has no active state.");
    writer.Line($"private bool IsEntryStillPending({state} refused) => ActiveIn[RegionOf(refused)] is null && (ParentOf(refused) is not {state} parent || IsActive(parent));");
    writer.Blank();
    writer.Line("// A state below a refused one is not entered either: the rest of that compound transition is not entered.");
    writer.Line($"private bool IsEntryBlocked({state} state)");
    writer.Open();
    writer.Line($"foreach (({Violated} _, {state} refused) in PendingEntryViolations)");
    writer.Open();
    writer.Line("if (state == refused || IsInside(state, refused))");
    writer.Open();
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();

    writer.Line("// The first invariant of the state that does not hold, in declaration order; null when all hold.");
    writer.Line($"private string? FirstViolatedInvariantOf({state} state)");
    writer.Open();
    writer.Line("switch (state)");
    writer.Open();
    foreach (StateModel s in model.States.Where(static s => s.Invariants.Length > 0))
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      InvariantModel[] invariants = s.Invariants.ToArray();
      for (int i = 0; i < invariants.Length; i++)
      {
        writer.Line($"if (!{CallTarget(invariants[i].Condition, InvariantMemberName(s, i))}(MachineContext))");
        writer.Open();
        writer.Line($"return {SymbolDisplay.FormatLiteral(invariants[i].Name, quote: true)};");
        writer.Close();
        writer.Blank();
      }

      writer.Line("return null;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("return null;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// Every active state of every region, outermost first: a container's violation is handled before its substates'.");
    writer.Line($"private {Violated}? FindActiveViolation(out {state} violated)");
    writer.Open();
    writer.Line($"foreach ({state} active in ActiveStateList())");
    writer.Open();
    writer.Line("if (FirstViolatedInvariantOf(active) is string name)");
    writer.Open();
    writer.Line("violated = active;");
    writer.Line($"return new {Violated}(StateNameOf(active), name);");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("violated = default;");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();

    writer.Line("// An active state's violation: its own .OnViolation() transitions, then its containers' (14.2.3.9.4).");
    writer.Line($"private bool DispatchViolation({state} state, {Violated} signal)");
    writer.Open();
    writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
    writer.Open();
    writer.Line("int row = SelectViolation(source, signal);");
    writer.Line("if (row >= 0)");
    writer.Open();
    writer.Line("FireRow(row, signal);");
    writer.Line("return true;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
    writer.Line("// A refused entry: only the refused state's own .OnViolation() transitions apply, and it is not exited.");
    writer.Line($"private bool DispatchViolationOnEntry({state} state, {Violated} signal)");
    writer.Open();
    writer.Line("int row = SelectViolation(state, signal);");
    writer.Line("if (row < 0)");
    writer.Open();
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
    writer.Line("FireRowOnEntry(row, signal);");
    writer.Line("return true;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalDeferral(Writer writer, MachineModel model, string state, string nameText)
  {
    StateModel[] deferring = model.States.Where(static s => s.Deferred.Length > 0).ToArray();
    writer.Line("// Deferrable triggers per state; a compatible subtype is deferred too (UML 2.5.1 14.2.3.4.4, 14.2.3.9.2).");
    writer.Line($"private static bool Defers({state} state, {SignalType} signal) => state switch");
    writer.Open();
    foreach (StateModel s in deferring)
    {
      writer.Line($"{state}.{s.Name} => signal is {string.Join(" or ", s.Deferred)},");
    }

    writer.Line("_ => false,");
    writer.Close(";");
    writer.Blank();
    string[] all = deferring.SelectMany(static s => s.Deferred).Distinct().ToArray();
    writer.Line($"private static bool IsDeferrable({SignalType} signal) => signal is {string.Join(" or ", all)};");
    writer.Blank();
    writer.Line($"private void Defer({SignalType} signal, {state} state)");
    writer.Open();
    writer.Line("if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity)");
    writer.Open();
    writer.Line("throw DeferredQueueFull(signal, state);");
    writer.Close();
    writer.Blank();
    writer.Line("DeferredPool.AddLast(signal);");
    writer.Line("ReleasedInFlight = null;");
    writer.Close();
    writer.Blank();
    writer.Line($"private global::System.InvalidOperationException DeferredQueueFull({SignalType} signal, {state} state) =>");
    writer.Indent();
    writer.Line($"new(\"Machine '{nameText}': state '\" + StateNameOf(state) + \"' defers \" + signal.GetType().Name + \", but the deferred queue is full (\" + global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity + \" signals).\");");
    writer.Outdent();
    writer.Blank();
    writer.Line("// Whether the step would defer the signal: the same plan as Dispatch, guards only, no behavior.");
    writer.Line($"private bool WouldDefer({SignalType} signal, out {state} deferring)");
    writer.Open();
    writer.Line($"{state}[] leaves = ActiveLeaves();");
    writer.Line($"int count = Plan(signal, leaves, new {state}[leaves.Length], new int[leaves.Length], out {state}? holder);");
    writer.Line("deferring = holder ?? default;");
    writer.Line("return count == 0 && holder is not null;");
    writer.Close();
    writer.Blank();
    writer.Line("// Every deferred signal goes back to the front of the pool, oldest first; one still deferred returns.");
    writer.Line("private void ReleaseDeferred()");
    writer.Open();
    writer.Line($"for (global::System.Collections.Generic.LinkedListNode<{SignalType}>? node = DeferredPool.Last; node is not null; node = node.Previous)");
    writer.Open();
    writer.Line("EventPool.AddFirst(node.Value);");
    writer.Close();
    writer.Blank();
    writer.Line("ReleasedCount += DeferredPool.Count;");
    writer.Line("DeferredPool.Clear();");
    writer.Close();
    writer.Blank();
    writer.Line("// Every accepted request not yet taken, oldest first: the deferred queue, then the released signals");
    writer.Line("// still waiting at the front of the pool. Fresh signals behind them are not included.");
    writer.Line($"private {SignalType}[] DeferredSnapshot()");
    writer.Open();
    writer.Line($"{SignalType}[] deferred = new {SignalType}[DeferredPool.Count + ReleasedCount];");
    writer.Line("DeferredPool.CopyTo(deferred, 0);");
    writer.Line($"global::System.Collections.Generic.LinkedListNode<{SignalType}>? node = EventPool.First;");
    writer.Line("for (int index = DeferredPool.Count; index < deferred.Length; index++)");
    writer.Open();
    writer.Line("deferred[index] = node!.Value;");
    writer.Line("node = node.Next;");
    writer.Close();
    writer.Blank();
    writer.Line("return deferred;");
    writer.Close();
    writer.Blank();
  }

  // Plan selects one transition per region walk, applies deferral and the conflict rule; Dispatch fires
  // what is left, in configuration order.
  private static void EmitOrthogonalDispatch
  (
    Writer writer,
    MachineModel model,
    OrthogonalLayout layout,
    TransitionModel[] transitions,
    TriggerModel[] triggers,
    string state,
    string nameText
  )
  {
    EmitSignalsHandledIn(writer, model.States.ToArray(), transitions, state);

    writer.Line("/// <summary>");
    writer.Line("/// Called when a dispatched signal enables no transition in any active region. The signal is");
    writer.Line("/// discarded (UML 2.5.1 14.2.3.9.1). Implement it to log the signal, or throw to refuse it.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The discarded signal.</param>");
    writer.Line("/// <param name=\"leaves\">The innermost active states, one per active region chain.</param>");
    writer.Line($"partial void OnUnhandled({SignalType} signal, global::System.Collections.Generic.IReadOnlyList<{state}> leaves);");
    writer.Blank();

    writer.Line($"private {OutcomeType} Dispatch({SignalType} signal)");
    writer.Open();
    writer.Line($"{state}[] leaves = ActiveLeaves();");
    writer.Line($"{state}[] sources = new {state}[leaves.Length];");
    writer.Line("int[] rows = new int[leaves.Length];");
    writer.Line(model.HasDeferrals
      ? $"int count = Plan(signal, leaves, sources, rows, out {state}? holder);"
      : "int count = Plan(signal, leaves, sources, rows, out _);");
    writer.Line("if (count == 0)");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line($"if (holder is {state} deferring)");
      writer.Open();
      writer.Line("Defer(signal, deferring);");
      writer.Line($"return {OutcomeType}.Deferred;");
      writer.Close();
      writer.Blank();
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("OnUnhandled(signal, leaves);");
    writer.Line($"return {OutcomeType}.Discarded;");
    writer.Close();
    writer.Blank();
    if (model.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("if (i == 0 || IsActive(sources[i]))");
    writer.Open();
    writer.Line("FireRow(rows[i], signal);");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"return {OutcomeType}.Taken;");
    writer.Close();
    writer.Blank();

    writer.Line("// From each active leaf, the innermost state with an enabled transition (guards only, no behavior), or the");
    writer.Line("// state that defers the signal; then the transitions a holding state blocks and the conflicts are removed");
    writer.Line("// (UML 2.5.1 14.2.3.9.4). Returns how many transitions fire; sources and rows hold them, in order.");
    writer.Line($"private int Plan({SignalType} signal, {state}[] leaves, {state}[] sources, int[] rows, out {state}? holder)");
    writer.Open();
    writer.Line("int count = 0;");
    writer.Line("holder = null;");
    if (model.HasDeferrals)
    {
      writer.Line($"global::System.Collections.Generic.List<{state}>? holding = null;");
    }

    writer.Line($"foreach ({state} leaf in leaves)");
    writer.Open();
    writer.Line($"for ({state}? level = leaf; level is {state} source; level = ParentOf(source))");
    writer.Open();
    writer.Line("int row = -1;");
    writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0 && row < 0; signalId = NextSignalIdOf(signal, signalId))");
    writer.Open();
    writer.Line("row = Select(source, signalId, signal);");
    writer.Close();
    writer.Blank();
    writer.Line("if (row >= 0)");
    writer.Open();
    writer.Line($"if (global::System.Array.IndexOf(sources, source, 0, count) < 0)");
    writer.Open();
    writer.Line("sources[count] = source;");
    writer.Line("rows[count] = row;");
    writer.Line("count++;");
    writer.Close();
    writer.Blank();
    writer.Line("break;");
    writer.Close();
    if (model.HasDeferrals)
    {
      writer.Blank();
      writer.Line("if (Defers(source, signal))");
      writer.Open();
      writer.Line("(holding ??= new()).Add(source);");
      writer.Line("break;");
      writer.Close();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
    if (model.HasDeferrals)
    {
      writer.Line("if (holding is not null)");
      writer.Open();
      writer.Line("// A container's transition never fires while a state inside it defers the signal.");
      writer.Line("holder = holding[0];");
      writer.Line("int kept = 0;");
      writer.Line("for (int i = 0; i < count; i++)");
      writer.Open();
      writer.Line("bool isBlocked = false;");
      writer.Line($"foreach ({state} held in holding)");
      writer.Open();
      writer.Line("isBlocked |= IsInside(held, sources[i]);");
      writer.Close();
      writer.Blank();
      writer.Line("if (!isBlocked)");
      writer.Open();
      writer.Line("sources[kept] = sources[i];");
      writer.Line("rows[kept] = rows[i];");
      writer.Line("kept++;");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line("count = kept;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (count < 2)");
    writer.Open();
    writer.Line("return count;");
    writer.Close();
    writer.Blank();
    writer.Line("// Conflicting transitions: the one whose source is inside the other's fires; unrelated sources throw.");
    writer.Line($"{state}?[] roots = new {state}?[count];");
    writer.Line("bool[] dropped = new bool[count];");
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("roots[i] = ExitRootOf(rows[i]);");
    writer.Close();
    writer.Blank();
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("for (int j = i + 1; j < count && !dropped[i]; j++)");
    writer.Open();
    writer.Line("if (dropped[j] || !Conflicts(sources[i], roots[i], sources[j], roots[j]))");
    writer.Open();
    writer.Line("continue;");
    writer.Close();
    writer.Blank();
    writer.Line("if (IsInside(sources[i], sources[j]))");
    writer.Open();
    writer.Line("dropped[j] = true;");
    writer.Close();
    writer.Line("else if (IsInside(sources[j], sources[i]))");
    writer.Open();
    writer.Line("dropped[i] = true;");
    writer.Close();
    writer.Line("else");
    writer.Open();
    writer.Line("throw new global::System.InvalidOperationException");
    writer.Line("(");
    writer.Indent();
    writer.Line($"\"Machine '{nameText}': the transitions from '\" + StateNameOf(sources[i]) + \"' and '\" + StateNameOf(sources[j]) + \"' on \" + SignalNameOf(signal) + \" are both enabled and exit a common state. \" +");
    writer.Line("\"Neither source is inside the other, so UML gives them no priority; Ramani fails fast instead of choosing arbitrarily (UML 2.5.1 14.2.3.9.4).\"");
    writer.Outdent();
    writer.Line(");");
    writer.Close();
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("int fired = 0;");
    writer.Line("for (int i = 0; i < count; i++)");
    writer.Open();
    writer.Line("if (!dropped[i])");
    writer.Open();
    writer.Line("sources[fired] = sources[i];");
    writer.Line("rows[fired] = rows[i];");
    writer.Line("fired++;");
    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line("return fired;");
    writer.Close();
    writer.Blank();

    writer.Line("// Two transitions conflict when the states they exit intersect; an internal transition (root null) exits");
    writer.Line("// nothing and conflicts only with a transition that exits its source (UML 2.5.1 14.2.3.9.4).");
    writer.Line($"private static bool Conflicts({state} first, {state}? firstRoot, {state} second, {state}? secondRoot) =>");
    writer.Indent();
    writer.Line($"firstRoot is {state} a");
    writer.Indent();
    writer.Line($"? secondRoot is {state} b ? IsSelfOrInside(a, b) || IsSelfOrInside(b, a) : IsSelfOrInside(second, a)");
    writer.Line($": secondRoot is {state} c && IsSelfOrInside(first, c);");
    writer.Outdent();
    writer.Outdent();
    writer.Blank();
    writer.Line($"private static bool IsSelfOrInside({state} state, {state} ancestor) => state == ancestor || IsInside(state, ancestor);");
    writer.Blank();

    writer.Line("// The listed signal type a signal matches first, by name, for messages (no reflection).");
    writer.Line($"private static string SignalNameOf({SignalType} signal) => SignalIdOf(signal) switch");
    writer.Open();
    foreach (TriggerModel trigger in triggers)
    {
      writer.Line($"{trigger.ConstName} => \"{trigger.SimpleName}\",");
    }

    writer.Line("_ => \"an unlisted signal\",");
    writer.Close(";");
    writer.Blank();

    writer.Line("// The outermost state a signal row exits: its source's ancestor in the least common ancestor region, the");
    writer.Line("// active state of the target's region for a local transition, null for an internal one.");
    writer.Line($"private {state}? ExitRootOf(int row) => row switch");
    writer.Open();
    for (int i = 0; i < transitions.Length; i++)
    {
      TransitionModel row = transitions[i];
      if (!row.IsSignalRow || row.IsInternal)
      {
        continue;
      }

      string root = row.IsLocal ? $"ActiveIn[{layout.LocalRegionId(row).ToString(System.Globalization.CultureInfo.InvariantCulture)}]" : $"{state}.{layout.ExitRoot(row)}";
      writer.Line($"{i.ToString(System.Globalization.CultureInfo.InvariantCulture)} => {root},");
    }

    writer.Line("_ => null,");
    writer.Close(";");
    writer.Blank();
  }

  // Select: for (source, signal id) the row the enabled transition is, evaluating guards only; -1 when
  // none is enabled. SelectCompletion and SelectViolation do the same for completion and violation rows.
  private static void EmitOrthogonalSelects(Writer writer, MachineModel model, TransitionModel[] transitions, TriggerModel[] triggers, string state, string nameText)
  {
    Dictionary<TransitionModel, int> indexes = new();
    for (int i = 0; i < transitions.Length; i++)
    {
      indexes[transitions[i]] = i;
    }

    TransitionModel[][] groups = Groups(transitions).Select(static group => group.ToArray()).ToArray();
    TransitionModel[][] signalGroups = groups.Where(static rows => rows[0].IsSignalRow).ToArray();
    writer.Line($"private int Select({state} source, int signalId, {SignalType} signal)");
    writer.Open();
    if (signalGroups.Length > 0)
    {
      writer.Line("switch (source, signalId)");
      writer.Open();
      foreach (TransitionModel[] rows in signalGroups)
      {
        TriggerModel trigger = triggers[rows[0].TriggerId];
        writer.Line($"case ({state}.{rows[0].Source}, {trigger.ConstName}):");
        writer.Indent();
        writer.Line(IsSelectInline(rows)
          ? $"return {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)};"
          : $"return Select{rows[0].Source}On{SignalStem(trigger)}(({trigger.SignalTypeName})signal);");
        writer.Outdent();
      }

      writer.Close();
      writer.Blank();
    }

    writer.Line("return -1;");
    writer.Close();
    writer.Blank();

    if (model.HasCompletions)
    {
      writer.Line($"private int SelectCompletion({state} state) => state switch");
      writer.Open();
      foreach (TransitionModel[] rows in groups.Where(static rows => rows[0].IsCompletion))
      {
        writer.Line(IsSelectInline(rows)
          ? $"{state}.{rows[0].Source} => {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)},"
          : $"{state}.{rows[0].Source} => Select{rows[0].Source}Completion(),");
      }

      writer.Line("_ => -1,");
      writer.Close(";");
      writer.Blank();
    }

    if (model.HasInvariants)
    {
      writer.Line($"private int SelectViolation({state} state, global::TimeWarp.Ramani.InvariantViolated signal) => state switch");
      writer.Open();
      foreach (TransitionModel[] rows in groups.Where(static rows => rows[0].IsViolation))
      {
        TriggerModel trigger = triggers[rows[0].TriggerId];
        writer.Line(IsSelectInline(rows)
          ? $"{state}.{rows[0].Source} => {indexes[rows[0]].ToString(System.Globalization.CultureInfo.InvariantCulture)},"
          : $"{state}.{rows[0].Source} => Select{rows[0].Source}On{SignalStem(trigger)}(signal),");
      }

      writer.Line("_ => -1,");
      writer.Close(";");
      writer.Blank();
    }

    foreach (TransitionModel[] rows in groups.Where(static rows => !IsSelectInline(rows)))
    {
      bool isCompletion = rows[0].IsCompletion;
      TriggerModel? trigger = isCompletion ? null : triggers[rows[0].TriggerId];
      string signalName = trigger?.SimpleName ?? "completion";
      writer.Line(isCompletion
        ? $"private int Select{rows[0].Source}Completion()"
        : $"private int Select{rows[0].Source}On{SignalStem(trigger!)}({trigger!.SignalTypeName} signal)");
      writer.Open();
      List<(int Index, string Name)> guarded = [];
      for (int i = 0; i < rows.Length; i++)
      {
        if (rows[i].IsElse || rows[i].Guard is null)
        {
          continue;
        }

        string guard = isCompletion
          ? $"{CallTarget(rows[i].Guard!, CompletionMemberName(rows, i, "Guard"))}(MachineContext)"
          : $"{CallTarget(rows[i].Guard!, MemberName(rows, i, trigger!, "Guard"))}(MachineContext, signal)";
        string enabled = $"enabled{i.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        writer.Line($"bool {enabled} = {guard};");
        guarded.Add((i, enabled));
      }

      if (guarded.Count > 1)
      {
        writer.Line($"if ({string.Join(" + ", guarded.Select(static g => $"({g.Name} ? 1 : 0)"))} > 1)");
        writer.Open();
        writer.Line($"throw {ConflictException(nameText, $"state '{rows[0].Source}'", signalName)};");
        writer.Close();
      }

      writer.Blank();
      foreach ((int index, string enabled) in guarded)
      {
        writer.Line($"if ({enabled})");
        writer.Open();
        writer.Line($"return {indexes[rows[index]].ToString(System.Globalization.CultureInfo.InvariantCulture)};");
        writer.Close();
        writer.Blank();
      }

      TransitionModel? fallback = rows.FirstOrDefault(static row => row.IsElse || row.Guard is null);
      writer.Line(fallback is null ? "return -1;" : $"return {indexes[fallback].ToString(System.Globalization.CultureInfo.InvariantCulture)};");
      writer.Close();
      writer.Blank();
    }
  }

  // One unguarded row that is the whole group is selected without a method.
  private static bool IsSelectInline(TransitionModel[] rows) => rows.Length == 1 && rows[0] is { Guard: null, IsElse: false };

  // FireRow: exit, effect, enter for one row (by its index). FireRowOnEntry: the same for a violation row of
  // a state that was refused on entry, which is not exited because it was never entered.
  private static void EmitOrthogonalFireRows(Writer writer, MachineModel model, OrthogonalLayout layout, TransitionModel[] transitions, TriggerModel[] triggers, string state)
  {
    Dictionary<TransitionModel, (TransitionModel[] Rows, int Index)> groupOf = new();
    foreach (IGrouping<(string Source, int TriggerId), TransitionModel> group in Groups(transitions))
    {
      TransitionModel[] rows = group.ToArray();
      for (int i = 0; i < rows.Length; i++)
      {
        groupOf[rows[i]] = (rows, i);
      }
    }

    writer.Line($"private void FireRow(int row, {SignalType}? signal)");
    writer.Open();
    writer.Line("switch (row)");
    writer.Open();
    for (int i = 0; i < transitions.Length; i++)
    {
      writer.Line($"case {i.ToString(System.Globalization.CultureInfo.InvariantCulture)}:");
      writer.Indent();
      EmitOrthogonalRowBody(writer, layout, transitions[i], groupOf[transitions[i]], triggers, isOnEntry: false);
      writer.Line("return;");
      writer.Outdent();
    }

    writer.Close();
    writer.Close();
    writer.Blank();

    if (!model.HasInvariants)
    {
      return;
    }

    writer.Line("private void FireRowOnEntry(int row, global::TimeWarp.Ramani.InvariantViolated signal)");
    writer.Open();
    writer.Line("switch (row)");
    writer.Open();
    for (int i = 0; i < transitions.Length; i++)
    {
      if (!transitions[i].IsViolation)
      {
        continue;
      }

      writer.Line($"case {i.ToString(System.Globalization.CultureInfo.InvariantCulture)}:");
      writer.Indent();
      EmitOrthogonalRowBody(writer, layout, transitions[i], groupOf[transitions[i]], triggers, isOnEntry: true);
      writer.Line("return;");
      writer.Outdent();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitOrthogonalRowBody
  (
    Writer writer,
    OrthogonalLayout layout,
    TransitionModel row,
    (TransitionModel[] Rows, int Index) group,
    TriggerModel[] triggers,
    bool isOnEntry
  )
  {
    TriggerModel? trigger = row.IsCompletion ? null : triggers[row.TriggerId];
    string signal = trigger is null ? "signal" : isOnEntry ? "signal" : $"({trigger.SignalTypeName})signal!";
    string? effect = EffectCall(group.Rows, group.Index, trigger, signal);
    if (row.IsInternal)
    {
      if (effect is not null)
      {
        writer.Line(effect);
      }

      return;
    }

    List<string> path;
    if (row.IsLocal)
    {
      // A local transition (14.2.3.8.1) exits only the region of its source that holds the target. The
      // entry path starts below the source, so it re-enters that region alone and never default-enters the
      // source's other regions, which stay as they are (conformance test
      // Local_transition_into_a_nested_composite_Should_LeaveTheOtherRegionsAlone).
      writer.Line($"ExitRegion({layout.LocalRegionId(row).ToString(System.Globalization.CultureInfo.InvariantCulture)});");
      path = layout.Hierarchy.EntryPath(row.Source, row.Target);
    }
    else
    {
      string root = layout.ExitRoot(row);
      if (!(isOnEntry && root == row.Source))
      {
        writer.Line($"Exit_{root}();");
      }

      path = layout.Hierarchy.EntryPath(layout.Hierarchy.Lca(row), row.Target);
    }

    if (effect is not null)
    {
      writer.Line(effect);
    }

    EmitOrthogonalEnterPath(writer, layout, path, 0);
  }

  // Enter_ for each state of the path, outermost first. At an orthogonal state the path continues in its
  // region and every other region is entered by default, in declaration order (UML 2.5.1 14.2.3.4.5). The
  // target, when composite, gets default entry.
  private static void EmitOrthogonalEnterPath(Writer writer, OrthogonalLayout layout, List<string> path, int index)
  {
    StateModel current = layout[path[index]];
    writer.Line($"Enter_{current.Name}();");
    if (index == path.Count - 1)
    {
      if (current.IsComposite)
      {
        writer.Line($"EnterInitial_{current.Name}();");
      }

      return;
    }

    StateModel next = layout[path[index + 1]];
    for (int region = 0; region < current.RegionCount; region++)
    {
      if (region == next.RegionIndex)
      {
        EmitOrthogonalEnterPath(writer, layout, path, index + 1);
      }
      else
      {
        EmitRegionInitial(writer, layout, current, region);
      }
    }
  }

  private static void EmitRegionInitial(Writer writer, OrthogonalLayout layout, StateModel composite, int region)
  {
    string initial = composite.RegionInitials()[region]!;
    writer.Line($"Enter_{initial}();");
    if (layout[initial].IsComposite)
    {
      writer.Line($"EnterInitial_{initial}();");
    }
  }

  // Enter_X: refused entry (060-007 invariants), the region slot, the entry behavior, then the completion
  // event of a simple state, or of the parent once every one of its regions holds a FinalState.
  private static void EmitOrthogonalEnter(Writer writer, MachineModel model, OrthogonalLayout layout, StateModel s, string state)
  {
    writer.Line($"private void Enter_{s.Name}()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line($"if (IsEntryBlocked({state}.{s.Name}))");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (s.Invariants.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{s.Name}) is string violated)");
      writer.Open();
      writer.Line($"PendingEntryViolations.Add((new global::TimeWarp.Ramani.InvariantViolated(\"{s.Name}\", violated), {state}.{s.Name}));");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"ActiveIn[{layout.RegionIdOf(s).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = {state}.{s.Name};");
    if (model.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (s.Entry is ActivityModel entry)
    {
      writer.Line($"{CallTarget(entry, $"{s.Name}EntryBehavior")}(MachineContext);");
    }

    if (!s.IsFinal && !s.IsComposite && model.Transitions.Any(transition => transition.IsCompletion && transition.Source == s.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
    }

    if (s.IsFinal && s.Parent is string parent && model.Transitions.Any(transition => transition.IsCompletion && transition.Source == parent))
    {
      StateModel owner = layout[parent];
      List<string> others = [];
      bool canComplete = true;
      for (int region = 0; region < owner.RegionCount; region++)
      {
        if (region == s.RegionIndex)
        {
          continue;
        }

        string[] regionFinals = model.States
          .Where(final => final.IsFinal && final.Parent == parent && final.RegionIndex == region)
          .Select(final => $"{state}.{final.Name}")
          .ToArray();
        canComplete &= regionFinals.Length > 0;
        others.Add($"ActiveIn[{layout.RegionIdsOf(owner)[region].ToString(System.Globalization.CultureInfo.InvariantCulture)}] is {string.Join(" or ", regionFinals)}");
      }

      if (canComplete && others.Count == 0)
      {
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
      }
      else if (canComplete)
      {
        writer.Line($"if ({string.Join(" && ", others)})");
        writer.Open();
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
        writer.Close();
      }
    }

    writer.Close();
    writer.Blank();
  }

  // Exit_X: its regions first, in reverse declaration order, then its exit behavior, then its slot.
  private static void EmitOrthogonalExit(Writer writer, OrthogonalLayout layout, StateModel s)
  {
    writer.Line($"private void Exit_{s.Name}()");
    writer.Open();
    int[] regions = layout.RegionIdsOf(s);
    for (int i = regions.Length - 1; i >= 0; i--)
    {
      writer.Line($"ExitRegion({regions[i].ToString(System.Globalization.CultureInfo.InvariantCulture)});");
    }

    if (s.Exit is ActivityModel exit)
    {
      writer.Line($"{CallTarget(exit, $"{s.Name}ExitBehavior")}(MachineContext);");
    }

    writer.Line($"ActiveIn[{layout.RegionIdOf(s).ToString(System.Globalization.CultureInfo.InvariantCulture)}] = null;");
    writer.Close();
    writer.Blank();
  }

  // ExitRegion (the region's active state and everything below it) and EnterInitial_<C> (default entry of
  // every region of a composite, in declaration order).
  private static void EmitOrthogonalEntries(Writer writer, OrthogonalLayout layout, StateModel[] states, string state, string nameText)
  {
    writer.Line("// Exits the region's active state, and every active state below it (UML 2.5.1 14.2.3.4.6).");
    writer.Line("private void ExitRegion(int region)");
    writer.Open();
    writer.Line($"switch (ActiveIn[region])");
    writer.Open();
    foreach (StateModel s in states)
    {
      writer.Line($"case {state}.{s.Name}:");
      writer.Indent();
      writer.Line($"Exit_{s.Name}();");
      writer.Line("return;");
      writer.Outdent();
    }

    writer.Line("case null:");
    writer.Indent();
    writer.Line("return;");
    writer.Outdent();
    writer.Line("default:");
    writer.Indent();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}': \" + RegionNameOf(region) + \" holds an unknown state.\");");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();

    foreach (StateModel composite in states.Where(static s => s.IsComposite))
    {
      writer.Line($"// Default entry of {composite.Name}: the initial transition of each of its regions, in declaration order (UML 2.5.1 14.2.3.4.5).");
      writer.Line($"private void EnterInitial_{composite.Name}()");
      writer.Open();
      for (int region = 0; region < composite.RegionCount; region++)
      {
        EmitRegionInitial(writer, layout, composite, region);
      }

      writer.Close();
      writer.Blank();
    }
  }

  // Emit-time view of the machine's regions: dense region ids and the exit root of each transition.
  private sealed class OrthogonalLayout
  {
    private readonly Dictionary<string, StateModel> ByName;
    private readonly Dictionary<(string Owner, int Index), int> RegionIds = [];

    public OrthogonalLayout(MachineModel model)
    {
      Hierarchy = new MachineHierarchy(model);
      ByName = model.States.ToDictionary(static state => state.Name, StringComparer.Ordinal);
      int next = 1;
      foreach (StateModel state in model.States)
      {
        for (int index = 0; index < state.RegionCount; index++)
        {
          RegionIds[(state.Name, index)] = next++;
        }
      }

      RegionCount = next;
    }

    public MachineHierarchy Hierarchy { get; }

    public int RegionCount { get; }

    public StateModel this[string name] => ByName[name];

    public int RegionIdOf(StateModel state) => state.Parent is string parent ? RegionIds[(parent, state.RegionIndex)] : 0;

    public int[] RegionIdsOf(StateModel state) => Enumerable.Range(0, state.RegionCount).Select(index => RegionIds[(state.Name, index)]).ToArray();

    // The outermost state an external transition exits: its source's ancestor below the least common ancestor.
    public string ExitRoot(TransitionModel row) => Hierarchy.ExitPath(row.Source, Hierarchy.Lca(row)).Last();

    // The region of a local transition's source that holds its target.
    public int LocalRegionId(TransitionModel row) => RegionIds[(row.Source, ByName[Hierarchy.ChildOn(row.Source, row.Target)].RegionIndex)];
  }
}
