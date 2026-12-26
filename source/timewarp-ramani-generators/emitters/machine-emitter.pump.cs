#region Purpose
// Emits the phase-4 run-to-completion pump: its fields, Send, Step, DispatchEventPool,
// NotifyStep, AbortStep and the shared catch/finally blocks of a step.
#endregion
#region Design
// Each dispatch owns its configuration and queue boundary. Abort discards only signals
// appended by this step. Older sends survive for the next drain, even behind a failed release.
// Keep the original exception type and identify the released signal in its Data.
// Start owns failures only until dispatch starts. Context and external effects are not reversible.
// - Step(signal): when the deferred queue is full and the current configuration would defer the
//   signal (WouldDefer: guards only, no behavior), it throws before anything runs. Then SettleStepStart
//   (invariants of the active states, at the start of the step), Dispatch, SettleStepEnd (the violation
//   found on entry, completion events with the invariants after each, the invariants again once no
//   completion is pending), then the step is reported with its accepted requests (DeferredSnapshot:
//   the deferred queue plus released signals not yet dispatched) and violations, then, when the
//   configuration changed, the deferred signals are released. One reported step per dispatched
//   signal; completions never surface alone. Start uses SettleStepEnd for the initial transition, and
//   returns to the empty configuration if initial entry, settling or observation fails.
//
// EmitPumpFields:
// The phase-4 pump's state, emitted only for the features the machine uses.
//
// EmitPumpSend:
// Send, ThrowIfStarted, DispatchEventPool, Step, NotifyStep and AbortStep of the phase-4
// pump. The pool is a deque when the machine defers: released signals go back to its front.
//
// EmitEnqueuePooled:
// Each entry carries the signal and whether Send or the mailbox must return its step. Machines
// with do-activities also carry an optional SendAsync waiter.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitPumpFields(Writer writer, MachineModel machineModel, string state)
  {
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

    if (machineModel.HasDoActivities)
    {
      writer.Line($"private {MailboxType}? Mailbox;");
      writer.Line("private long LastActivation;");
      writer.Line("private long DroppedActivityEndCount;");
      foreach (StateModel stateModel in machineModel.StatesEquatableArray.Where(static stateModel => stateModel.DoActivityModel is not null))
      {
        writer.Line($"private long {stateModel.Name}Activation;");
        writer.Line($"private global::System.Threading.CancellationTokenSource? {stateModel.Name}Cancellation;");
        writer.Line($"private {TaskType}? {stateModel.Name}Activity;");
        if (stateModel.IsComposite)
        {
          writer.Line($"private bool {stateModel.Name}IsDoDone;");
        }
      }
    }

    if (machineModel.HasInvariants)
    {
      writer.Line("private readonly global::System.Collections.Generic.List<global::TimeWarp.Ramani.InvariantViolated> StepViolations = new();");
      if (machineModel.HasOrthogonalStates)
      {
        writer.Line($"private readonly global::System.Collections.Generic.List<(global::TimeWarp.Ramani.InvariantViolated Violation, {state} State)> PendingEntryViolations = new();");
      }
      else
      {
        writer.Line("private global::TimeWarp.Ramani.InvariantViolated? PendingViolation;");
        writer.Line($"private {state} ViolatedState;");
        writer.Line("private bool IsViolationOnEntry;");
      }
    }
  }

  private static void EmitAbortFinally(Writer writer, MachineModel machineModel)
  {
    writer.Line("catch when (starting)");
    writer.Open();
    writer.Line("AbortStep();");
    writer.Line("IsStarted = false;");
    writer.Line("MachineContext = default!;");
    writer.Line(machineModel.HasOrthogonalStates ? "global::System.Array.Clear(ActiveIn);" : "State = default;");
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      string name = stateModel.Name;
      if (stateModel.HistoryModel is not null)
      {
        writer.Line($"{name}History = null;");
      }

      if (stateModel.IsSubmachineState)
      {
        writer.Line($"{name}Submachine = new();");
        writer.Line($"{name}SubmachineResult = default;");
      }

      if (stateModel.DoActivityModel is not null)
      {
        writer.Line($"Abort{name}Activity();");
        if (stateModel.IsComposite)
        {
          writer.Line($"{name}IsDoDone = false;");
        }
      }
    }

    writer.Line("throw;");
    writer.Close();
    if (!machineModel.HasDoActivities)
    {
      writer.Line("finally");
      writer.Open();
      writer.Line("IsInStep = false;");
      writer.Close();
    }
  }

  private static void EmitPumpSend(Writer writer, MachineModel machineModel, string state, string nameText)
  {
    if (machineModel.HasDoActivities)
    {
      EmitActivitySend(writer, machineModel, nameText);
    }
    else
    {
      EmitStepSend(writer, machineModel, nameText);
    }

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    EmitPumpSteps(writer, machineModel, state);
  }

  private static void EmitStepSend(Writer writer, MachineModel machineModel, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). Returns the step this call ran, the same instance");
    writer.Line("/// reported to <see cref=\"global::TimeWarp.Ramani.IMachineStepObserver.OnStep\"/>. From a behavior");
    writer.Line("/// the signal is queued and this call returns null; that step is reported when the pool drains it.");
    if (machineModel.HasOrthogonalStates)
    {
      writer.Line("/// The signal is offered to every active region in one step (14.2.3.9.4).");
    }

    if (machineModel.HasDeferrals)
    {
      writer.Line("/// A signal that enables no transition is deferred when an active state defers it, otherwise");
      writer.Line("/// discarded and reported to OnUnhandled.");
    }
    else
    {
      writer.Line("/// A signal that enables no transition is discarded and reported to OnUnhandled.");
    }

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
    EmitEnqueuePooled(writer, machineModel.HasDeferrals, "signal", "false");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    EmitEnqueuePooled(writer, machineModel.HasDeferrals, "signal", "true");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("return DispatchEventPool();");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
    writer.Close();
    writer.Blank();
    EmitExplicitInterfaceSend(writer, machineModel.ContextTypeName);
  }

  private static void EmitPumpSteps(Writer writer, MachineModel machineModel, string state)
  {
    writer.Line($"private {StepType}? DispatchEventPool()");
    writer.Open();
    writer.Line($"{StepType}? answer = null;");
    if (machineModel.HasDeferrals)
    {
      writer.Line("while (true)");
      writer.Open();
      writer.Line("if (IsReleasePending)");
      writer.Open();
      writer.Line("IsReleasePending = false;");
      writer.Line("ReleaseDeferred();");
      writer.Close();
      writer.Blank();
      writer.Line("if (EventPool.Count == 0)");
      writer.Open();
      writer.Line("return answer;");
      writer.Close();
      writer.Blank();
      writer.Line("PooledSignal pooled = EventPool.First!.Value;");
      writer.Line("EventPool.RemoveFirst();");
      writer.Line("bool isReleased = ReleasedCount > 0;");
      writer.Line("if (isReleased)");
      writer.Open();
      writer.Line("ReleasedCount--;");
      writer.Line("ReleasedInFlight = pooled.Signal;");
      writer.Close();
      writer.Blank();
      writer.Line($"{StepType}? step = DispatchPooled(pooled, isReleased);");
      writer.Line("if (pooled.ReturnsStep)");
      writer.Open();
      writer.Line("answer = step;");
      writer.Close();
      writer.Close();
    }
    else
    {
      writer.Line("while (EventPool.Count > 0)");
      writer.Open();
      writer.Line("PooledSignal pooled = EventPool.Dequeue();");
      writer.Line($"{StepType}? step = DispatchPooled(pooled);");
      writer.Line("if (pooled.ReturnsStep)");
      writer.Open();
      writer.Line("answer = step;");
      writer.Close();
      writer.Close();
      writer.Line("return answer;");
    }

    writer.Close();
    writer.Blank();

    writer.Line("// One run-to-completion step: invariants checked before dispatch (facts can drift between steps), the");
    writer.Line("// signal dispatched, then completion events and invariants settled before the step is reported.");
    writer.Line(machineModel.HasDeferrals ? $"private {StepType}? DispatchPooled(PooledSignal pooled, bool isReleased)" : $"private {StepType}? DispatchPooled(PooledSignal pooled)");
    writer.Open();
    writer.Line($"{SignalType} signal = pooled.Signal;");
    EmitStepCheckpoint(writer, machineModel, state);

    if (machineModel.HasDeferrals)
    {
      writer.Line("// A full deferred queue refuses the signal before any behavior runs (MachineLimits).");
      writer.Line($"if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity && WouldDefer(signal, out {state} deferring))");
      writer.Open();
      writer.Line("throw DeferredQueueFull(signal, deferring);");
      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasInvariants)
    {
      writer.Line("StepViolations.Clear();");
    }

    writer.Line("BeginTransitions();");
    bool settles = machineModel.HasRunToCompletionPump || machineModel.HasOrthogonalStates;
    if (settles)
    {
      writer.Line("SettleStepStart();");
    }

    string dispatch = machineModel.DispatchReturnsOutcome || machineModel.HasOrthogonalStates
      ? "Dispatch(signal)"
      : $"Dispatch(signal) ? {OutcomeType}.Taken : {OutcomeType}.Ignored";
    writer.Line($"{OutcomeType} outcome = {dispatch};");
    if (machineModel.HasDeferrals)
    {
      writer.Line("ReleasedInFlight = null;");
    }

    if (settles)
    {
      writer.Line("SettleStepEnd();");
    }

    if (machineModel.HasDeferrals)
    {
      writer.Line(machineModel.HasOrthogonalStates ? "bool isChanged = !IsSameConfiguration(before);" : "bool isChanged = State != before;");
      string noViolations = machineModel.HasInvariants ? " && StepViolations.Count == 0" : string.Empty;
      writer.Line($"if (isReleased && outcome == {OutcomeType}.Deferred && !isChanged{noViolations})");
      writer.Open();
      writer.Line("// A released signal deferred again: nothing changed, so no new step is reported.");
      writer.Line("return null;");
      writer.Close();
      writer.Blank();
    }

    if (machineModel.HasDoActivities)
    {
      writer.Line($"{StepType}? step = NotifyStep(signal, outcome, pooled.ReturnsStep || pooled.Waiter is not null);");
      EmitCompleteWaiter(writer);
    }
    else
    {
      writer.Line($"{StepType}? step = NotifyStep(signal, outcome, pooled.ReturnsStep);");
    }

    if (machineModel.HasDeferrals)
    {
      writer.Line("if (isChanged && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("// The active configuration changed: deferred signals go back to the front of the pool (14.2.3.4.4).");
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Line("return step;");
    EmitStepRollback(writer, machineModel, isActivityEnd: false);
    writer.Close();
    writer.Blank();

    EmitNotifyStep(writer, machineModel);

    writer.Line("private void AbortStep(int keep = 0)");
    writer.Open();
    EmitDiscardNewSignals(writer, machineModel);
    if (machineModel.HasDeferrals)
    {
      writer.Line($"if (ReleasedInFlight is {SignalType} inFlight)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(inFlight);");
      writer.Line("ReleasedInFlight = null;");
      writer.Close();
      writer.Blank();
      writer.Line("for (; ReleasedCount > 0; ReleasedCount--)");
      writer.Open();
      writer.Line("DeferredPool.AddLast(EventPool.First!.Value.Signal);");
      writer.Line("EventPool.RemoveFirst();");
      writer.Close();
      writer.Blank();
      writer.Line("IsReleasePending = DeferredPool.Count > 0;");
    }

    if (machineModel.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    if (machineModel.HasInvariants)
    {
      if (machineModel.HasOrthogonalStates)
      {
        writer.Line("PendingEntryViolations.Clear();");
      }
      else
      {
        writer.Line("PendingViolation = null;");
        writer.Line("IsViolationOnEntry = false;");
      }
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitEnqueuePooled(Writer writer, bool linked, string signal, string returnsStep, string? waiter = null)
  {
    string entry = waiter is null ? $"new PooledSignal({signal}, {returnsStep})" : $"new PooledSignal({signal}, {returnsStep}, {waiter})";
    writer.Line(linked ? $"EventPool.AddLast({entry});" : $"EventPool.Enqueue({entry});");
  }

  private static void EmitCompleteWaiter(Writer writer)
  {
    writer.Line($"if (pooled.Waiter is global::System.Threading.Tasks.TaskCompletionSource<{StepType}> waiter)");
    writer.Open();
    writer.Line("waiter.TrySetResult(step!);");
    writer.Close();
  }

  private static void EmitExplicitInterfaceSend(Writer writer, string context)
  {
    writer.Line($"void {RestorableType}<{context}>.Send({SignalType} signal)");
    writer.Open();
    writer.Line("Send(signal);");
    writer.Close();
    writer.Blank();
  }

  private static void EmitDiscardNewSignals(Writer writer, MachineModel machineModel)
  {
    bool linked = machineModel.HasDeferrals;
    if (!linked)
    {
      writer.Line("// Move older signals behind the failed step's sends before dropping those sends.");
      writer.Line("for (int index = 0; index < keep; index++)");
      writer.Open();
      writer.Line("EventPool.Enqueue(EventPool.Dequeue());");
      writer.Close();
    }

    writer.Line("while (EventPool.Count > keep)");
    writer.Open();
    string assignment = machineModel.HasDoActivities ? "PooledSignal dropped = " : string.Empty;
    if (linked)
    {
      if (machineModel.HasDoActivities)
      {
        writer.Line("PooledSignal dropped = EventPool.Last!.Value;");
      }

      writer.Line("EventPool.RemoveLast();");
    }
    else
    {
      writer.Line(assignment + "EventPool.Dequeue();");
    }

    if (machineModel.HasDoActivities)
    {
      writer.Line("dropped.Waiter?.TrySetException(new global::System.InvalidOperationException(\"Machine '\" + MachineName + \"' dropped this signal because the step that queued it failed.\"));");
    }

    writer.Close();
  }

  private static void EmitNotifyStep(Writer writer, MachineModel machineModel)
  {
    writer.Line("private global::System.Collections.Generic.List<global::TimeWarp.Ramani.FiredTransition>? StepTransitions;");
    writer.Line("private void BeginTransitions() => StepTransitions = MachineStepObserver is null ? null : new();");
    writer.Blank();
    writer.Line($"private {StepType}? NotifyStep({SignalType}? signal, {OutcomeType} outcome, bool required = false)");
    writer.Open();
    writer.Line("if (MachineStepObserver is null && !required)");
    writer.Open();
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    List<string> members = ["FiredTransitions = StepTransitions?.ToArray() ?? global::System.Array.Empty<global::TimeWarp.Ramani.FiredTransition>()"];
    if (machineModel.HasDeferrals)
    {
      members.Add("Deferred = DeferredSnapshot()");
    }

    if (machineModel.HasInvariants)
    {
      members.Add("Violations = StepViolations.ToArray()");
    }

    if (machineModel.HasRefuseStep)
    {
      members.Add(RefusalReasonMember);
    }

    string initializer = " { " + string.Join(", ", members) + " }";
    writer.Line($"{StepType} step = new {StepType}(signal, outcome, MachineConfiguration){initializer};");
    writer.Line("StepTransitions = null;");
    writer.Line("MachineStepObserver?.OnStep(step);");
    writer.Line("return step;");
    writer.Close();
    writer.Blank();
  }
}
