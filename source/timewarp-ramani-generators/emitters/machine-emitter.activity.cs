#region Purpose
// Emits the doActivity support and event pump: Send and SendAsync through the
// MachineMailbox, the activity start, run and abort plumbing, and the activity-end steps.
#endregion
#region Design
// doActivity and event pump, emitted only for a machine with a `.Do(...)`
// (MachineModel.HasDoActivities); any other machine keeps the code above. Decisions are in StateBuilder
// Design and MachineMailbox Design (TimeWarp.Ramani); the mechanics are at EmitActivityPump:
// - Start and Restore run as the pump's consumer (MachineMailbox.RunExclusive). Send posts to the
//   mailbox and returns; SendAsync returns Task<MachineStep> for that signal (the observer's instance).
//   From a behavior both put the signal in the run-to-completion pool. SendAsync's task completes with
//   the step after the current one (a TaskCompletionSource on the pool entry, not Task.CompletedTask).
//   Awaiting it from that behavior deadlocks. Completion, WhenIdleAsync, HostCancellation and
//   DroppedActivityEnds are the host's view of the pump. IsInStep is not emitted: the mailbox knows
//   whether a step runs.
// - Enter_X starts the activity after the entry behavior and does not queue X's completion event (a
//   state with a doActivity completes when the activity completes); Exit_X aborts it before the exit
//   behavior. A final substate queues its composite's completion only when the composite's activity
//   is done (<X>IsDoDone).
// - Fault rows (`.OnFault<T>()`) are never inline: Fire<s>OnDoActivityFaulted tests the exception type
//   before the guard, and a row is enabled only when no row with a deeper (more specific) exception
//   type is. They are kept out of the signal switch, SignalsHandledIn and the HandledSignals arrays.
//
// EmitActivitySend:
// Send and SendAsync of a machine with a doActivity. Every host signal goes through the pump
// (MachineMailbox): Send posts and returns, SendAsync returns the signal's MachineStep. A signal sent
// by a behavior during a step (the calling thread is the consumer) stays in the run-to-completion pool
// and runs after the current step, before the next posted item (14.2.3.9.1). SendAsync from that
// thread returns a task completed with the step when the pool reaches it.
//
// EmitActivityPump:
// The doActivity plumbing and the pump's public surface. Decisions in StateBuilder Design
// (TimeWarp.Ramani) and MachineMailbox Design; the mechanics:
// - Start<X>Activity (from Enter_X, after the entry behavior): a new activation id, a token source
//   linked to HostCancellation, and Run<X>Activity on the thread pool.
// - Run<X>Activity awaits the activity and posts DoActivityCompleted or DoActivityFaulted to the
//   pump's activity lane. An OperationCanceledException while its own token is cancelled (exit or
//   host) posts nothing. It never touches the machine's state.
// - Abort<X>Activity (from Exit_X, before the exit behavior): clears the activation id (a later end
//   is stale), cancels the token without running its callbacks on the pump (CancelAsync; the source is
//   disposed once they ran) and hands the task to WhenIdleAsync.
// - ProcessPumpItem is the mailbox's step: a host signal joins the run-to-completion pool, an
//   activity end is StepActivityEnd; then the pool drains (behavior-sent and released signals).
//   An unwaited failure stops the pump, so abort every activity left running or restarted by rollback.
// - StepActivityEnd drops a stale end (DroppedActivityEnds) before anything runs; otherwise it is a
//   step like Step: invariants, DispatchActivityEnd, completions, report, deferred release.
// - DispatchActivityEnd: a completion clears the activation, runs the result behavior and queues the
//   state's completion event (a composite's only when its region is final); a fault clears it and
//   goes to DispatchFault (the state's fault rows, then its containers'), else a typed exception.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitActivitySend(Writer writer, MachineModel machineModel, string nameText)
  {
    bool linked = machineModel.HasDeferrals;
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal through the event pump: it runs in its own run-to-completion step on the pump, after the");
    writer.Line("/// items already queued (UML 2.5.1 14.2.3.9.1). Safe from any thread; returns before the step runs. From a");
    writer.Line("/// behavior, the signal runs after the current step. A signal that enables no transition is deferred");
    writer.Line("/// when an active state defers it, otherwise discarded and reported to OnUnhandled.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line($"public void Send({SignalType} signal)");
    writer.Open();
    EmitStartedCheck(writer, nameText);
    writer.Line("if (PumpMailbox.IsConsumerThread)");
    writer.Open();
    EmitEnqueuePooled(writer, linked, "signal", "false");
    writer.Line("return;");
    writer.Close();
    writer.Blank();
    writer.Line("PumpMailbox.Post(signal);");
    writer.Close();
    writer.Blank();

    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal through the event pump and returns a task that completes with that signal's");
    writer.Line("/// <see cref=\"global::TimeWarp.Ramani.MachineStep\"/>, the same instance reported to");
    writer.Line("/// <see cref=\"global::TimeWarp.Ramani.IMachineStepObserver.OnStep\"/>, or faults with the exception");
    writer.Line("/// the step threw (the machine keeps running). From a behavior the signal is queued and the task");
    writer.Line("/// completes after the current step. Awaiting it from that behavior deadlocks.");
    writer.Line("/// </summary>");
    writer.Line("/// <param name=\"signal\">The signal.</param>");
    writer.Line("/// <returns>A task that completes with the signal's step.</returns>");
    writer.Line($"public {TaskType}<{StepType}> SendAsync({SignalType} signal)");
    writer.Open();
    EmitStartedCheck(writer, nameText);
    writer.Line("if (PumpMailbox.IsConsumerThread)");
    writer.Open();
    writer.Line($"global::System.Threading.Tasks.TaskCompletionSource<{StepType}> done = new(global::System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);");
    EmitEnqueuePooled(writer, linked, "signal", "false", "done");
    writer.Line("return done.Task;");
    writer.Close();
    writer.Blank();
    writer.Line("return PumpMailbox.PostAndWaitAsync(signal);");
    writer.Close();
    writer.Blank();
  }

  private static void EmitStartedCheck(Writer writer, string nameText)
  {
    writer.Line("global::System.ArgumentNullException.ThrowIfNull(signal);");
    writer.Line("if (!IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is not started. Call Start or Restore first.\");");
    writer.Close();
    writer.Blank();
  }

  private static void EmitActivityPump
  (
    Writer writer,
    MachineModel machineModel,
    StateModel[] states,
    TransitionModel[] transitions,
    string state,
    string nameText,
    MachineHierarchy? machineHierarchy
  )
  {
    StateModel[] doStates = states.Where(static stateModel => stateModel.DoActivityModel is not null).ToArray();
    string context = machineModel.ContextTypeName;
    const string Completed = "global::TimeWarp.Ramani.DoActivityCompleted";
    const string Faulted = "global::TimeWarp.Ramani.DoActivityFaulted";

    writer.Line("/// <summary>Gets or sets the host's token. Each doActivity's token is linked to it; cancelling it ends the activities");
    writer.Line("/// without a fault and cancels <see cref=\"Completion\"/>. Set it before Start or Restore.</summary>");
    writer.Line($"public {CancellationTokenType} HostCancellation {{ get; set; }}");
    writer.Blank();
    writer.Line("/// <summary>Gets the number of doActivity ends dropped because their activation was no longer current (the state was exited).</summary>");
    writer.Line("public long DroppedActivityEnds => global::System.Threading.Interlocked.Read(ref DroppedActivityEndCount);");
    writer.Blank();
    writer.Line("/// <summary>Gets a task that completes when a final state of the top region is active, faults when a step nobody");
    writer.Line("/// awaits fails (the pump stops), and is cancelled when <see cref=\"HostCancellation\"/> is cancelled.</summary>");
    writer.Line($"public {TaskType} Completion => PumpMailbox.Completion;");
    writer.Blank();
    writer.Line("/// <summary>Waits until the queues are empty, no step runs, and every exited state's doActivity has unwound.");
    writer.Line("/// If the pump fails, it cancels all running doActivities and this method waits for them to unwind.</summary>");
    writer.Line("/// <returns>A task that completes when the pump is idle.</returns>");
    writer.Line($"public {TaskType} WhenIdleAsync() => PumpMailbox.WhenIdleAsync();");
    writer.Blank();

    writer.Line($"private {MailboxType} PumpMailbox");
    writer.Open();
    writer.Line("get");
    writer.Open();
    writer.Line($"{MailboxType}? mailbox = global::System.Threading.Volatile.Read(ref Mailbox);");
    writer.Line("if (mailbox is null)");
    writer.Open();
    writer.Line($"global::System.Threading.Interlocked.CompareExchange(ref Mailbox, new {MailboxType}(MachineName, ProcessPumpItem), null);");
    writer.Line("mailbox = Mailbox!;");
    writer.Close();
    writer.Blank();
    writer.Line("return mailbox;");
    writer.Close();
    writer.Close();
    writer.Blank();

    writer.Line("// One item from the pump: a host signal joins the run-to-completion pool; an activity end is its own step.");
    writer.Line("// Returns the host signal's step (the mailbox completes PostAndWaitAsync with it). For an activity end");
    writer.Line("// the value is unused and may be null.");
    writer.Line($"private {StepType}? ProcessPumpItem({SignalType} item, bool isActivityEnd, bool isWaited)");
    writer.Open();
    writer.Line("try");
    writer.Open();
    writer.Line("if (isActivityEnd)");
    writer.Open();
    writer.Line("StepActivityEnd(item);");
    writer.Close();
    writer.Line("else");
    writer.Open();
    EmitEnqueuePooled(writer, machineModel.HasDeferrals, "item", "true");
    writer.Close();
    writer.Blank();
    writer.Line("return DrainSignals(isWaited);");
    writer.Close();
    writer.Line("catch (global::System.Exception exception) when (!isWaited)");
    writer.Open();
    writer.Line("global::System.InvalidOperationException stopped = new(\"Machine '\" + MachineName + \"' stopped after a step failed; see Completion.\", exception);");
    writer.Line("foreach (PooledSignal pooled in EventPool)");
    writer.Open();
    writer.Line("pooled.Waiter?.TrySetException(stopped);");
    writer.Close();
    writer.Line("EventPool.Clear();");
    foreach (StateModel stateModel in doStates)
    {
      writer.Line($"Abort{stateModel.Name}Activity();");
    }

    writer.Line("throw;");
    writer.Close();
    writer.Close();
    writer.Blank();

    EmitActivityDrain(writer, machineModel);

    writer.Line("// A doActivity end: dropped when its activation is not current, else one run-to-completion step.");
    writer.Line($"private {StepType}? StepActivityEnd({SignalType} end)");
    writer.Open();
    writer.Line("if (!IsCurrentActivation(end))");
    writer.Open();
    writer.Line("global::System.Threading.Interlocked.Increment(ref DroppedActivityEndCount);");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    EmitStepCheckpoint(writer, machineModel, state, isActivityEnd: true);

    if (machineModel.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("BeginTransitions();");
    writer.Line("SettleStepStart();");
    writer.Line($"{OutcomeType} outcome;");
    writer.Line("if (IsCurrentActivation(end))");
    writer.Open();
    writer.Line("outcome = DispatchActivityEnd(end);");
    writer.Close();
    writer.Line("else");
    writer.Open();
    writer.Line("// A start-of-step violation transition left the state: the end is stale now.");
    writer.Line("global::System.Threading.Interlocked.Increment(ref DroppedActivityEndCount);");
    writer.Line($"outcome = {OutcomeType}.Ignored;");
    writer.Close();
    writer.Blank();
    writer.Line("SettleStepEnd();");
    writer.Line($"{StepType}? step = NotifyStep(end, outcome);");
    if (machineModel.HasDeferrals)
    {
      writer.Line("if (State != before && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Line("return step;");
    EmitStepRollback(writer, machineModel, isActivityEnd: true);
    writer.Close();
    writer.Blank();

    writer.Line($"private bool IsCurrentActivation({SignalType} end) => end switch");
    writer.Open();
    writer.Line($"{Completed} completed => completed.Activation != 0 && ActivationOf(completed.State) == completed.Activation,");
    writer.Line($"{Faulted} faulted => faulted.Activation != 0 && ActivationOf(faulted.State) == faulted.Activation,");
    writer.Line("_ => false,");
    writer.Close(";");
    writer.Blank();

    writer.Line("private long ActivationOf(string state) => state switch");
    writer.Open();
    foreach (StateModel stateModel in doStates)
    {
      writer.Line($"\"{stateModel.Name}\" => {stateModel.Name}Activation,");
    }

    writer.Line("_ => 0,");
    writer.Close(";");
    writer.Blank();

    bool hasCompletion(string name) => transitions.Any(transitionModel => transitionModel.IsCompletion && transitionModel.Source == name);
    writer.Line("// A current activity end: its completion runs the result behavior and generates the completion event");
    writer.Line("// (UML 2.5.1 14.2.3.8.3); its fault is dispatched to the fault transitions.");
    writer.Line($"private {OutcomeType} DispatchActivityEnd({SignalType} end)");
    writer.Open();
    writer.Line($"if (end is {Completed} completed)");
    writer.Open();
    writer.Line("switch (completed.State)");
    writer.Open();
    foreach (StateModel stateModel in doStates)
    {
      DoActivityModel doActivityModel = stateModel.DoActivityModel!;
      writer.Line($"case \"{stateModel.Name}\":");
      writer.Indent();
      writer.Line($"{stateModel.Name}Activation = 0;");
      if (doActivityModel.ResultTypeName is string resultType && doActivityModel.ResultActivityModel is ActivityModel activityModel)
      {
        writer.Line($"{CallTarget(activityModel, $"{stateModel.Name}DoResult")}(MachineContext, ({resultType})completed.Result!);");
      }

      if (stateModel.IsComposite)
      {
        writer.Line($"{stateModel.Name}IsDoDone = true;");
        string[] finals = states.Where(otherStateModel => otherStateModel.IsFinal && otherStateModel.Parent == stateModel.Name).Select(otherStateModel => $"{state}.{otherStateModel.Name}").ToArray();
        if (hasCompletion(stateModel.Name) && finals.Length > 0)
        {
          writer.Line($"if (State is {string.Join(" or ", finals)})");
          writer.Open();
          writer.Line($"CompletionPool.Enqueue({state}.{stateModel.Name});");
          writer.Close();
        }
      }
      else if (hasCompletion(stateModel.Name))
      {
        writer.Line($"CompletionPool.Enqueue({state}.{stateModel.Name});");
      }

      writer.Line($"return {OutcomeType}.Taken;");
      writer.Outdent();
    }

    writer.Close();
    writer.Close();
    writer.Blank();
    writer.Line($"if (end is {Faulted} faulted && TryStateOf(faulted.State, out {state} faultedState))");
    writer.Open();
    writer.Line("switch (faultedState)");
    writer.Open();
    foreach (StateModel stateModel in doStates)
    {
      writer.Line($"case {state}.{stateModel.Name}:");
      writer.Indent();
      writer.Line($"{stateModel.Name}Activation = 0;");
      writer.Line("break;");
      writer.Outdent();
    }

    writer.Close();
    writer.Blank();
    if (machineModel.HasFaults)
    {
      writer.Line("if (DispatchFault(faultedState, faulted))");
      writer.Open();
      writer.Line($"return {OutcomeType}.Taken;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("throw new global::TimeWarp.Ramani.MachineDoActivityFaultedException(MachineName, faulted.State, faulted.Exception);");
    writer.Close();
    writer.Blank();
    writer.Line($"return {OutcomeType}.Ignored;");
    writer.Close();
    writer.Blank();

    if (machineModel.HasFaults)
    {
      string[] faultSources = transitions.Where(static transitionModel => transitionModel.IsFault).Select(static transitionModel => transitionModel.Source).Distinct().ToArray();
      TriggerModel faultTriggerModel = machineModel.TriggersEquatableArray.ToArray()[transitions.First(static transitionModel => transitionModel.IsFault).TriggerId];
      writer.Line("// A doActivity fault: the owning state's fault transitions, then its containers' (14.2.3.9.4 priority).");
      writer.Line($"private bool DispatchFault({state} state, {Faulted} signal)");
      writer.Open();
      if (machineHierarchy is not null)
      {
        writer.Line($"for ({state}? level = state; level is {state} source; level = ParentOf(source))");
        writer.Open();
        writer.Line("switch (source)");
      }
      else
      {
        writer.Line("switch (state)");
      }

      writer.Open();
      foreach (string source in faultSources)
      {
        writer.Line($"case {state}.{source}:");
        writer.Indent();
        writer.Line($"if ({FireName(source, faultTriggerModel)}(signal))");
        writer.Open();
        writer.Line("return true;");
        writer.Close();
        writer.Blank();
        writer.Line("break;");
        writer.Outdent();
      }

      writer.Close();
      if (machineHierarchy is not null)
      {
        writer.Close();
      }

      writer.Blank();
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("// Restore: every restored state with a doActivity starts it again, outermost first, as the pump's consumer.");
    writer.Line("private void ResumeActivities()");
    writer.Open();
    writer.Line("PumpMailbox.RunExclusive(() =>");
    writer.Open();
    foreach (StateModel stateModel in doStates)
    {
      writer.Line($"if (IsActive({state}.{stateModel.Name}))");
      writer.Open();
      writer.Line($"Start{stateModel.Name}Activity();");
      writer.Close();
    }

    writer.Close(");");
    writer.Close();
    writer.Blank();

    foreach (StateModel stateModel in doStates)
    {
      DoActivityModel doActivityModel = stateModel.DoActivityModel!;
      string name = SymbolDisplay.FormatLiteral(stateModel.Name, quote: true);
      writer.Line($"private void Start{stateModel.Name}Activity()");
      writer.Open();
      writer.Line("long activation = ++LastActivation;");
      writer.Line($"{stateModel.Name}Activation = activation;");
      if (stateModel.IsComposite)
      {
        writer.Line($"{stateModel.Name}IsDoDone = false;");
      }

      writer.Line("global::System.Threading.CancellationTokenSource cancellation = global::System.Threading.CancellationTokenSource.CreateLinkedTokenSource(HostCancellation);");
      writer.Line($"{stateModel.Name}Cancellation = cancellation;");
      writer.Line($"{context} context = MachineContext;");
      writer.Line($"{CancellationTokenType} token = cancellation.Token;");
      writer.Line($"{stateModel.Name}Activity = {TaskType}.Run(() => Run{stateModel.Name}Activity(context, activation, token));");
      writer.Close();
      writer.Blank();

      writer.Line($"// Runs on the thread pool, beside the state; it only posts to the pump (never runs a transition here).");
      writer.Line($"private async {TaskType} Run{stateModel.Name}Activity({context} context, long activation, {CancellationTokenType} cancellationToken)");
      writer.Open();
      writer.Line("try");
      writer.Open();
      string call = $"{CallTarget(doActivityModel.ActivityModel, $"{stateModel.Name}DoActivity")}(context, cancellationToken)";
      if (doActivityModel.ResultTypeName is string resultType)
      {
        writer.Line($"{resultType} result = await {call}.ConfigureAwait(false);");
        writer.Line($"PumpMailbox.PostActivityEnd(new {Completed}({name}, activation, result));");
      }
      else
      {
        writer.Line($"await {call}.ConfigureAwait(false);");
        writer.Line($"PumpMailbox.PostActivityEnd(new {Completed}({name}, activation, null));");
      }

      writer.Close();
      writer.Line("catch (global::System.OperationCanceledException) when (cancellationToken.IsCancellationRequested)");
      writer.Open();
      writer.Line("// Aborted by exit or by the host: not a fault, and the state does not complete (14.2.3.4.6).");
      writer.Close();
      writer.Line("catch (global::System.Exception exception)");
      writer.Open();
      writer.Line($"PumpMailbox.PostActivityEnd(new {Faulted}({name}, activation, exception));");
      writer.Close();
      writer.Close();
      writer.Blank();

      writer.Line($"private void Abort{stateModel.Name}Activity()");
      writer.Open();
      writer.Line($"{stateModel.Name}Activation = 0;");
      writer.Line($"{TaskType}? activity = {stateModel.Name}Activity;");
      writer.Line($"{stateModel.Name}Activity = null;");
      writer.Line("if (activity is not null)");
      writer.Open();
      writer.Line("PumpMailbox.TrackUnwinding(activity);");
      writer.Close();
      writer.Blank();
      writer.Line($"if ({stateModel.Name}Cancellation is global::System.Threading.CancellationTokenSource cancellation)");
      writer.Open();
      writer.Line($"{stateModel.Name}Cancellation = null;");
      writer.Line("// Callbacks run off the pump. The source is disposed only after the activity has unwound: its");
      writer.Line("// catch filter reads the token, and a disposed source would turn an own-cancel into a fault.");
      writer.Line($"{TaskType} cancelled = cancellation.CancelAsync();");
      writer.Line($"{TaskType} unwound = activity is null ? cancelled : {TaskType}.WhenAll(cancelled, activity);");
      writer.Line("_ = unwound.ContinueWith(static (_, source) => ((global::System.Threading.CancellationTokenSource)source!).Dispose(), cancellation, global::System.Threading.Tasks.TaskScheduler.Default);");
      writer.Close();
      writer.Close();
      writer.Blank();
    }
  }
}
