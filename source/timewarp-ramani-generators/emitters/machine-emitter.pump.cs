#region Purpose
// Emits the phase-4 run-to-completion pump: its fields, Send, Step, DispatchEventPool,
// NotifyStep, AbortStep and the shared catch/finally blocks of a step.
#endregion
#region Design
// Phase 4 pump, emitted only for a machine that defers, has invariants or has completion
// transitions (MachineModel.HasRunToCompletionPump); any other machine keeps the code above. Decisions
// are in StateBuilder Design (TimeWarp.Ramani); the mechanics:
// - Step(signal): when the deferred queue is full and the current configuration would defer the
//   signal (WouldDefer: guards only, no behavior), it throws before anything runs. Then SettleStepStart
//   (invariants of the active states, at the start of the step), Dispatch, SettleStepEnd (the violation
//   found on entry, completion events with the invariants after each, the invariants again once no
//   completion is pending), then the step is reported with its accepted requests (DeferredSnapshot:
//   the deferred queue plus released signals not yet dispatched) and violations, then, when the
//   configuration changed, the deferred signals are released. One reported step per dispatched
//   signal; completions never surface alone. Start uses SettleStepEnd for the initial transition, and
//   clears IsStarted again when it fails with no state entered (HasEnteredState).
//
// EmitPumpFields:
// The phase-4 pump's state, emitted only for the features the machine uses.
//
// EmitPumpSend:
// Send, ThrowIfStarted, DispatchEventPool, Step, NotifyStep and AbortStep of the phase-4
// pump. The pool is a deque when the machine defers: released signals go back to its front.
//
// EmitEnqueuePooled:
// One pool entry: the signal, the SendAsync waiter (null for a synchronous send), and whether Send
// or the mailbox must return this entry's step. A struct, so the queue node is the only allocation.
//
// EmitFaultPooled:
// Faults every waiter still queued, then drops the entries. A throw already faulted the signal that
// was in flight; these are signals a behavior queued from the aborted step.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitPumpFields(Writer writer, MachineModel model, string state)
  {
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

    if (model.HasDoActivities)
    {
      writer.Line($"private {MailboxType}? Mailbox;");
      writer.Line("private long LastActivation;");
      writer.Line("private long DroppedActivityEndCount;");
      foreach (StateModel s in model.States.Where(static s => s.DoActivity is not null))
      {
        writer.Line($"private long {s.Name}Activation;");
        writer.Line($"private global::System.Threading.CancellationTokenSource? {s.Name}Cancellation;");
        writer.Line($"private {TaskType}? {s.Name}Activity;");
        if (s.IsComposite)
        {
          writer.Line($"private bool {s.Name}IsDoDone;");
        }
      }
    }

    if (model.HasInvariants)
    {
      writer.Line("private readonly global::System.Collections.Generic.List<global::TimeWarp.Ramani.InvariantViolated> StepViolations = new();");
      writer.Line("private global::TimeWarp.Ramani.InvariantViolated? PendingViolation;");
      writer.Line($"private {state} ViolatedState;");
      writer.Line("private bool IsViolationOnEntry;");
      writer.Line("private bool HasEnteredState;");
    }
  }

  private static void EmitAbortFinally(Writer writer, string? notStartedCondition = null, bool hasStepFlag = true)
  {
    writer.Line("catch");
    writer.Open();
    writer.Line("AbortStep();");
    if (notStartedCondition is not null)
    {
      writer.Line(notStartedCondition);
      writer.Open();
      writer.Line("IsStarted = false;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("throw;");
    writer.Close();
    if (hasStepFlag)
    {
      writer.Line("finally");
      writer.Open();
      writer.Line("IsInStep = false;");
      writer.Close();
    }
  }

  private static void EmitPumpSend(Writer writer, MachineModel model, string state, string nameText)
  {
    if (model.HasDoActivities)
    {
      EmitActivitySend(writer, model, nameText);
    }
    else
    {
      EmitStepSend(writer, model, nameText);
    }

    writer.Line("private void ThrowIfStarted()");
    writer.Open();
    writer.Line("if (IsStarted)");
    writer.Open();
    writer.Line($"throw new global::System.InvalidOperationException(\"Machine '{nameText}' is already started.\");");
    writer.Close();
    writer.Close();
    writer.Blank();

    EmitPumpSteps(writer, model, state);
  }

  private static void EmitStepSend(Writer writer, MachineModel model, string nameText)
  {
    writer.Line("/// <summary>");
    writer.Line("/// Sends a signal. It is dispatched now, or after the current step when sent from a behavior");
    writer.Line("/// (UML 2.5.1 14.2.3.9.1 run-to-completion). Returns the step this call ran, the same instance");
    writer.Line("/// reported to <see cref=\"global::TimeWarp.Ramani.IMachineStepObserver.OnStep\"/>. From a behavior");
    writer.Line("/// the signal is queued and this call returns null; that step is reported when the pool drains it.");
    writer.Line("/// A signal that enables no transition is deferred when an active state defers it, otherwise");
    writer.Line("/// discarded and reported to OnUnhandled.");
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
    EmitSubmachineSendCheck(writer, model, nameText);
    writer.Line("if (IsInStep)");
    writer.Open();
    EmitEnqueuePooled(writer, model.HasDeferrals, "signal", "null", "false");
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    EmitEnqueuePooled(writer, model.HasDeferrals, "signal", "null", "true");
    writer.Line("IsInStep = true;");
    writer.Line("try");
    writer.Open();
    writer.Line("return DispatchEventPool();");
    writer.Close();
    EmitAbortFinally(writer);
    writer.Close();
    writer.Blank();
    EmitExplicitInterfaceSend(writer, model.ContextTypeName);
  }

  private static void EmitPumpSteps(Writer writer, MachineModel model, string state)
  {
    writer.Line($"private {StepType}? DispatchEventPool()");
    writer.Open();
    writer.Line($"{StepType}? answer = null;");
    if (model.HasDeferrals)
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
      writer.Line($"{StepType}? step = Step(pooled, isReleased);");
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
      writer.Line($"{StepType}? step = Step(pooled);");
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
    writer.Line(model.HasDeferrals ? $"private {StepType}? Step(PooledSignal pooled, bool isReleased)" : $"private {StepType}? Step(PooledSignal pooled)");
    writer.Open();
    writer.Line($"{SignalType} signal = pooled.Signal;");
    writer.Line("try");
    writer.Open();
    if (model.HasDeferrals)
    {
      writer.Line("// A full deferred queue refuses the signal before any behavior runs (MachineLimits).");
      writer.Line($"if (DeferredPool.Count >= global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity && WouldDefer(signal, out {state} deferring))");
      writer.Open();
      writer.Line("throw DeferredQueueFull(signal, deferring);");
      writer.Close();
      writer.Blank();
      writer.Line($"{state} before = State;");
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
      writer.Line("bool isChanged = State != before;");
    }

    if (model.HasDeferrals)
    {
      string noViolations = model.HasInvariants ? " && StepViolations.Count == 0" : string.Empty;
      writer.Line($"if (isReleased && outcome == {OutcomeType}.Deferred && !isChanged{noViolations})");
      writer.Open();
      writer.Line("// A released signal deferred again: nothing changed, so no new step is reported.");
      writer.Line("return null;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"{StepType}? step = NotifyStep(signal, outcome, pooled.ReturnsStep || pooled.Waiter is not null);");
    EmitCompleteWaiter(writer);
    if (model.HasDeferrals)
    {
      writer.Line("if (isChanged && DeferredPool.Count > 0)");
      writer.Open();
      writer.Line("// The active configuration changed: deferred signals go back to the front of the pool (14.2.3.4.4).");
      writer.Line("IsReleasePending = true;");
      writer.Close();
    }

    writer.Line("return step;");
    writer.Close();
    writer.Line("catch (global::System.Exception exception)");
    writer.Open();
    writer.Line("pooled.Waiter?.TrySetException(exception);");
    writer.Line("throw;");
    writer.Close();
    writer.Close();
    writer.Blank();

    EmitNotifyStep(writer, model);

    writer.Line("// A failed step: queued signals were sent from an aborted step and are dropped. Released deferred");
    writer.Line("// signals not yet dispatched were accepted earlier, so they go back to the deferred queue, the one");
    writer.Line("// in flight first (still set only when the step failed before the signal was committed), in order.");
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
      writer.Line("DeferredPool.AddLast(EventPool.First!.Value.Signal);");
      writer.Line("EventPool.RemoveFirst();");
      writer.Close();
      writer.Blank();
      writer.Line("IsReleasePending = DeferredPool.Count > 0;");
    }

    EmitFaultPooled(writer, model.HasDeferrals);
    if (model.HasCompletions)
    {
      writer.Line("CompletionPool.Clear();");
    }

    if (model.HasInvariants)
    {
      writer.Line("PendingViolation = null;");
      writer.Line("IsViolationOnEntry = false;");
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitCatchClearFinally(Writer writer)
  {
    writer.Line("catch");
    writer.Open();
    EmitFaultPooled(writer, linked: false);
    writer.Line("throw;");
    writer.Close();
    writer.Line("finally");
    writer.Open();
    writer.Line("IsInStep = false;");
    writer.Close();
  }

  private static void EmitEnqueuePooled(Writer writer, bool linked, string signal, string waiter, string returnsStep)
  {
    string entry = $"new PooledSignal({signal}, {waiter}, {returnsStep})";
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

  private static void EmitFaultPooled(Writer writer, bool linked)
  {
    writer.Line(linked ? "while (EventPool.First is not null)" : "while (EventPool.Count > 0)");
    writer.Open();
    if (linked)
    {
      writer.Line("PooledSignal dropped = EventPool.First!.Value;");
      writer.Line("EventPool.RemoveFirst();");
    }
    else
    {
      writer.Line("PooledSignal dropped = EventPool.Dequeue();");
    }

    writer.Line("dropped.Waiter?.TrySetException(new global::System.InvalidOperationException(\"Machine '\" + MachineName + \"' dropped this signal because the step that queued it failed.\"));");
    writer.Close();
  }

  private static void EmitNotifyStep(Writer writer, MachineModel model)
  {
    writer.Line($"private {StepType}? NotifyStep({SignalType}? signal, {OutcomeType} outcome, bool required = false)");
    writer.Open();
    writer.Line("if (StepObserver is null && !required)");
    writer.Open();
    writer.Line("return null;");
    writer.Close();
    writer.Blank();
    List<string> members = [];
    if (model.HasDeferrals)
    {
      members.Add("Deferred = DeferredSnapshot()");
    }

    if (model.HasInvariants)
    {
      members.Add("Violations = StepViolations.ToArray()");
    }

    if (model.HasRefuseStep)
    {
      members.Add(RefusalReasonMember);
    }

    string initializer = members.Count == 0 ? string.Empty : " { " + string.Join(", ", members) + " }";
    writer.Line($"{StepType} step = new {StepType}(signal, outcome, Configuration){initializer};");
    writer.Line("StepObserver?.OnStep(step);");
    writer.Line("return step;");
    writer.Close();
    writer.Blank();
  }
}
