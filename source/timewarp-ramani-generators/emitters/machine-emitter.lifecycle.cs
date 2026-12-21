#region Purpose
// Emits the machine's lifecycle surface: Start, Restore(state, context), Restore(snapshot) with the
// state name tables, the restorable surface (DefinitionHash, MachineConfiguration, MachineStepObserver)
// and the Send of a machine without the phase-4 pump.
#endregion
#region Design
// Restorable surface: the machine type implements IRestorableMachine<TContext>.
//   DefinitionHash        const, MachineDefinitionHash over the model (see machine-definition-hash.cs).
//   MachineConfiguration  the active configuration by state name (14.2.3.1); EmptyMachineConfiguration
//                         before Start.
//   MachineStepObserver   told after every completed step: Start reports Started after the initial
//                         entry; each dispatched signal reports Taken or Ignored (task 008: or Refused,
//                         with its reason). Dispatch returns whether a transition fired, or the outcome
//                         when the machine has refusals. A step that throws reports nothing.
//   Restore(snapshot, ctx) refuses a different DefinitionHash, a configuration that is not exactly one
//                         known state name, then sets State and binds the context. No behavior runs
//                         (14.2.3.4.5) and no step is reported. StateNameOf/TryStateOf map names with
//                         switches, so there is still no Enum.Parse or ToString reflection.
//
// EmitStart:
// Emission requires an initial state: SM004 is an error, and a machine with errors is not emitted.
// Start runs as the pump's consumer, so an activity that ends at once waits for it.
// An initial state refused by its invariant, with no handler that enters
// another state, leaves nothing entered. Start did not happen, so it can be called again.
//
// EmitRestorableSurface:
// The active submachines' configurations are part of this one (MachineSubmachineSlot).
//
// EmitRestoreSnapshot:
// The snapshot overload. Checks run before anything changes, and no behavior runs.
//
// EmitStateNames:
// StateNameOf and TryStateOf: state names by switch, so there is no Enum.Parse or ToString reflection.
//
// EmitRestore:
// A composite state is active only with a substate, so the innermost state is restored.
// a submachine state needs its submachine's configuration, so only Restore(snapshot) restores it.
//
// EmitRestoreTail:
// The last statement of every Restore. 060-008: a restored state with a doActivity starts it again.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitStart(Writer writer, MachineModel machineModel, string context, MachineHierarchy? machineHierarchy)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and runs the initial transition: the initial state is entered and");
    writer.Line("/// its entry behavior runs (UML 2.5.1 14.2.3.9.1). Signals sent meanwhile are dispatched after.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    if (machineModel.HasDoActivities)
    {
      writer.Line($"public void Start({context} context)");
      writer.Open();
      writer.Line("ThrowIfStarted();");
      writer.Line("PumpMailbox.ObserveHostCancellation(HostCancellation);");
      writer.Line("PumpMailbox.RunExclusive(() => StartStep(context));");
      writer.Line("if (IsCompleted)");
      writer.Open();
      writer.Line("PumpMailbox.Complete();");
      writer.Close();
      writer.Close();
      writer.Blank();
      writer.Line($"private void StartStep({context} context)");
    }
    else
    {
      writer.Line($"public void Start({context} context)");
    }

    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("MachineContext = context;");
    writer.Line("IsStarted = true;");
    if (!machineModel.HasDoActivities)
    {
      writer.Line("IsInStep = true;");
    }

    writer.Line("try");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line($"Enter_{machineModel.InitialState}();");
    if (machineHierarchy is not null && machineHierarchy[machineModel.InitialState!].IsComposite)
    {
      writer.Line($"EnterInitial_{machineModel.InitialState}();");
    }

    if (machineModel.HasRunToCompletionPump)
    {
      writer.Line("SettleStepEnd();");
    }

    writer.Line($"NotifyStep(null, {OutcomeType}.Started);");
    writer.Line("DispatchEventPool();");
    writer.Close();
    if (machineModel.HasRunToCompletionPump)
    {
      EmitAbortFinally(writer, machineModel.HasInvariants ? "if (!HasEnteredState)" : null, hasStepFlag: !machineModel.HasDoActivities);
    }
    else
    {
      EmitCatchClearFinally(writer);
    }
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestorableSurface(Writer writer, string context, MachineHierarchy? machineHierarchy, bool hasHistory, bool hasSubmachines)
  {
    writer.Line("/// <summary>Gets or sets the observer told about each completed run-to-completion step (060-005).</summary>");
    writer.Line("public global::TimeWarp.Ramani.IMachineStepObserver? MachineStepObserver { get; set; }");
    writer.Blank();
    writer.Line("/// <summary>Gets the active state configuration; empty before Start or Restore (UML 2.5.1 14.2.3.1).</summary>");
    string activeStates = machineHierarchy is null ? "new string[] { StateNameOf(State) }" : "ActiveStatesOf(State)";
    string history = hasHistory ? ", HistorySlots()" : string.Empty;
    if (hasSubmachines)
    {
      history += ", submachines: SubmachineSlots()";
    }

    writer.Line($"public {ConfigurationType} MachineConfiguration => IsStarted ? new {ConfigurationType}({activeStates}{history}) : {ConfigurationType}.EmptyMachineConfiguration;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.Name => MachineName;");
    writer.Blank();
    writer.Line($"string {RestorableType}<{context}>.DefinitionHash => DefinitionHash;");
    writer.Blank();
  }

  private static void EmitRestoreSnapshot
  (
    Writer writer,
    MachineModel machineModel,
    StateModel[] states,
    string state,
    string context,
    string nameText,
    MachineHierarchy? machineHierarchy,
    StateModel[] histories
  )
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and restores a stored configuration without running any entry, exit or");
    writer.Line("/// effect behavior: the restored state was already active, it is not entered again (UML 2.5.1 14.2.3.4.5).");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"snapshot\">The stored definition hash and configuration.</param>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line("/// <exception cref=\"global::TimeWarp.Ramani.MachineDefinitionChangedException\">The snapshot was taken under another definition.</exception>");
    writer.Line("/// <exception cref=\"global::TimeWarp.Ramani.MachineConfigurationNotValidException\">The configuration is not valid for this definition.</exception>");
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
    if (machineHierarchy is null)
    {
      writer.Line("if (snapshot.MachineConfiguration.ActiveStates.Count != 1)");
      writer.Open();
      writer.Line("throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.MachineConfiguration, \"a flat machine has exactly one active state\");");
      writer.Close();
      writer.Blank();
      writer.Line("if (!TryStateOf(snapshot.MachineConfiguration.ActiveStates[0], out " + state + " state))");
      writer.Open();
      writer.Line($"throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.MachineConfiguration, \"'\" + snapshot.MachineConfiguration.ActiveStates[0] + \"' is not a state of machine '{nameText}'\");");
      writer.Close();
      writer.Blank();
      writer.Line("if (snapshot.MachineConfiguration.History.Count != 0)");
      writer.Open();
      writer.Line("throw new global::TimeWarp.Ramani.MachineConfigurationNotValidException(MachineName, snapshot.MachineConfiguration, \"the machine has no history pseudostate\");");
      writer.Close();
      writer.Blank();
      EmitRestoreSubmachines(writer, machineModel, "snapshot.MachineConfiguration", "state", "context");
      writer.Line("MachineContext = context;");
      writer.Line("State = state;");
      EmitRestoreDeferred(writer, machineModel);
      EmitRestoreTail(writer, machineModel);
      writer.Close();
      writer.Blank();
    }
    else
    {
      EmitRestoreHierarchy(writer, machineModel, state, nameText, histories);
    }

    EmitStateNames(writer, states, state, nameText);
  }

  private static void EmitStateNames(Writer writer, StateModel[] states, string state, string nameText)
  {
    writer.Line($"private static string StateNameOf({state} state) => state switch");
    writer.Open();
    foreach (StateModel stateModel in states)
    {
      writer.Line($"{state}.{stateModel.Name} => \"{stateModel.Name}\",");
    }

    writer.Line($"_ => throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"Not a state of machine '{nameText}'.\"),");
    writer.Close(";");
    writer.Blank();

    writer.Line($"private static bool TryStateOf(string name, out {state} state)");
    writer.Open();
    writer.Line("switch (name)");
    writer.Open();
    foreach (StateModel stateModel in states)
    {
      writer.Line($"case \"{stateModel.Name}\":");
      writer.Indent();
      writer.Line($"state = {state}.{stateModel.Name};");
      writer.Line("return true;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    writer.Line("state = default;");
    writer.Line("return false;");
    writer.Outdent();
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestore(Writer writer, MachineModel machineModel, StateModel[] states, string state, string context, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Binds the context object and makes <paramref name=\"state\"/> the active state without running");
    writer.Line("/// any behavior, for a configuration observed or journaled elsewhere.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"state\">The state to make active. It must be a state of this machine.</param>");
    writer.Line("/// <param name=\"context\">The context object passed to every behavior.</param>");
    writer.Line($"public void Restore({state} state, {context} context)");
    writer.Open();
    writer.Line("ThrowIfStarted();");
    writer.Line("switch (state)");
    writer.Open();
    StateModel[] restorable = states.Where(static stateModel => !stateModel.IsComposite && !stateModel.IsSubmachineState).ToArray();
    foreach (StateModel stateModel in restorable)
    {
      writer.Line($"case {state}.{stateModel.Name}:");
    }

    if (restorable.Length > 0)
    {
      writer.Indent();
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Line("default:");
    writer.Indent();
    string notRestorable = restorable.Length == states.Length
      ? "Not a state"
      : machineModel.HasSubmachineStates ? "Not a simple or final state (restore a submachine state with Restore(snapshot, context))" : "Not a simple or final state";
    writer.Line($"throw new global::System.ArgumentOutOfRangeException(nameof(state), state, \"{notRestorable} of machine '{nameText}'.\");");
    writer.Outdent();
    writer.Close();
    writer.Blank();
    writer.Line("MachineContext = context;");
    writer.Line("State = state;");
    EmitRestoreTail(writer, machineModel);
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestoreTail(Writer writer, MachineModel machineModel)
  {
    writer.Line("IsStarted = true;");
    if (machineModel.HasDoActivities)
    {
      writer.Line("PumpMailbox.ObserveHostCancellation(HostCancellation);");
      writer.Line("ResumeActivities();");
    }
  }

  private static void EmitSend(Writer writer, MachineModel machineModel, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). Returns the step this call ran, the same instance");
    writer.Line("/// reported to <see cref=\"global::TimeWarp.Ramani.IMachineStepObserver.OnStep\"/>. From a behavior");
    writer.Line("/// the signal is queued and this call returns null; that step is reported when the pool drains it.");
    writer.Line("/// A signal that enables no transition is discarded and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line("/// <returns>The step this call ran, or null when the signal was queued from a behavior.</returns>");
    writer.Line($"public {StepType}? Send({SignalType} signal)");
    writer.Open();
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
    EmitSubmachineSendCheck(writer, machineModel, nameText);
    writer.Line("if (IsInStep)");
    writer.Open();
    EmitEnqueuePooled(writer, linked: false, "signal", "null", "false");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    EmitEnqueuePooled(writer, linked: false, "signal", "null", "true");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("return DispatchEventPool();");
    writer.Close();
    EmitCatchClearFinally(writer);
    writer.Close();
    writer.Blank();
    EmitExplicitInterfaceSend(writer, machineModel.ContextTypeName);

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line($"private {StepType}? DispatchEventPool()");
    writer.Open();
    writer.Line($"{StepType}? answer = null;");
    writer.Line("while (EventPool.Count > 0)");
    writer.Open();
    writer.Line("PooledSignal pooled = EventPool.Dequeue();");
    writer.Line("try");
    writer.Open();
    string outcome = machineModel.DispatchReturnsOutcome
      ? "Dispatch(pooled.Signal)"
      : $"Dispatch(pooled.Signal) ? {OutcomeType}.Taken : {OutcomeType}.Ignored";
    writer.Line($"{StepType}? step = NotifyStep(pooled.Signal, {outcome}, pooled.ReturnsStep || pooled.Waiter is not null);");
    EmitCompleteWaiter(writer);
    writer.Line("if (pooled.ReturnsStep)");
    writer.Open();
    writer.Line("answer = step;");
    writer.Close();
    writer.Close();
    writer.Line("catch (global::System.Exception exception)");
    writer.Open();
    writer.Line("pooled.Waiter?.TrySetException(exception);");
    writer.Line("throw;");
    writer.Close();
    writer.Close();
    writer.Line("return answer;");
    writer.Close();
    writer.Blank();

    EmitNotifyStep(writer, machineModel);
  }
}
