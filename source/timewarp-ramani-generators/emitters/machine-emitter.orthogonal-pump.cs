#region Purpose
// Emits the run-to-completion pump of a machine with an orthogonal state (060-010): Send, the
// step, completion events over every region, and deferral.
#endregion
#region Design
// Completion (14.2.3.8.3 with 14.2.3.6). A simple state with completion rows queues its completion
// event after its entry behavior. Entering a FinalState queues the parent's completion event only when
// every region of the parent then holds a FinalState (the parent "completes when all its orthogonal
// Regions have reached a FinalState"). Completion events run before the step is reported, as in 060-007.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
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

    if (model.HasRefuseStep)
    {
      initializers.Add(RefusalReasonMember);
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
    // Task 008 review M1: Plan takes the refusal out parameter when a state refuses explicitly. Dispatch
    // defers before it refuses, so a holder still means the signal would be deferred.
    string refusalOut = HasExplicitRefusals(model) ? ", out _" : string.Empty;
    writer.Line($"int count = Plan(signal, leaves, new {state}[leaves.Length], new int[leaves.Length], out {state}? holder{refusalOut});");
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
}
