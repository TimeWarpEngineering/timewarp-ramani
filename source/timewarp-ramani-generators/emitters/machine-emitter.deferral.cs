#region Purpose
// Emits deferral: the deferred queue's release and restore checks, and WouldDefer, the
// guard-only walk Step asks before a full deferred queue would refuse a signal.
#endregion
#region Design
// Phase 4 pump, continued from machine-emitter.pump.cs:
// - Deferral: EventPool is a deque (LinkedList). Dispatch checks Defers(level, signal) at each level
//   after that level's rows, innermost first. ReleaseDeferred moves the whole deferred queue to the
//   front of the pool in order and counts them (ReleasedCount); a released signal deferred again
//   with nothing changed is not reported. AbortStep returns undispatched released signals to the
//   deferred queue, the one in flight first. ReleasedInFlight is cleared when the signal is committed
//   (review M9): Defer has queued it, a signal row is about to exit or run its effect, or OnUnhandled is
//   about to run. A throw before that (start-of-step check, guard or junction conflict, a full deferred
//   queue) parks it; a throw after it does not, so no behavior runs twice. Restore refuses deferred signals the machine cannot defer (IsDeferrable).
//
// EmitRestoreDeferredChecks:
// A snapshot's deferred queue is checked with the rest, before anything changes.
//
// EmitWouldDefer:
// Whether Dispatch would defer the signal in the current configuration. The same
// walk as Dispatch (innermost first, each state's rows before its deferral), evaluating guards and
// junction selections only, which run no behavior. Step asks it only when the deferred queue is full,
// so a refused deferral fails the step before any behavior runs.
// Dispatch tries a level's explicit refusals before its deferral; a refused
// signal is not deferred, so a full deferred queue does not throw for it.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitRestoreDeferredChecks(Writer writer, MachineModel machineModel, string nameText)
  {
    const string NotValid = "global::TimeWarp.Ramani.MachineConfigurationNotValidException";
    if (!machineModel.HasDeferrals)
    {
      writer.Line("if (snapshot.Deferred.Count != 0)");
      writer.Open();
      writer.Line($"throw new {NotValid}(MachineName, snapshot.MachineConfiguration, \"the machine defers no signal, but the snapshot holds deferred signals\");");
      writer.Close();
      writer.Blank();
      return;
    }

    writer.Line("if (snapshot.Deferred.Count > global::TimeWarp.Ramani.MachineLimits.DeferredQueueCapacity)");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, snapshot.MachineConfiguration, \"the snapshot holds more deferred signals than the deferred queue capacity\");");
    writer.Close();
    writer.Blank();
    writer.Line($"foreach ({SignalType} deferred in snapshot.Deferred)");
    writer.Open();
    writer.Line("if (deferred is null || !IsDeferrable(deferred))");
    writer.Open();
    writer.Line($"throw new {NotValid}(MachineName, snapshot.MachineConfiguration, \"a deferred signal of type '\" + deferred?.GetType().Name + \"' is not deferred by any state of machine '{nameText}'\");");
    writer.Close();
    writer.Close();
    writer.Blank();
  }

  private static void EmitRestoreDeferred(Writer writer, MachineModel machineModel)
  {
    if (!machineModel.HasDeferrals)
    {
      return;
    }

    writer.Line($"foreach ({SignalType} deferred in snapshot.Deferred)");
    writer.Open();
    writer.Line("DeferredPool.AddLast(deferred);");
    writer.Close();
    writer.Blank();
    writer.Line("IsReleasePending = DeferredPool.Count > 0;");
  }

  private static void EmitDeferralPump
  (
    Writer writer,
    MachineModel machineModel,
    StateModel[] states,
    string state,
    string nameText,
    MachineHierarchy? machineHierarchy
  )
  {
    StateModel[] deferring = states.Where(static stateModel => stateModel.DeferredEquatableArray.Length > 0).ToArray();
    writer.Line("// Deferrable triggers per state; a compatible subtype is deferred too (UML 2.5.1 14.2.3.4.4, 14.2.3.9.2).");
    writer.Line($"private static bool Defers({state} state, {SignalType} signal) => state switch");
    writer.Open();
    foreach (StateModel stateModel in deferring)
    {
      writer.Line($"{state}.{stateModel.Name} => signal is {string.Join(" or ", stateModel.DeferredEquatableArray)},");
    }

    writer.Line("_ => false,");
    writer.Close(";");
    writer.Blank();

    string[] all = deferring.SelectMany(static stateModel => stateModel.DeferredEquatableArray).Distinct().ToArray();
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

    if (machineModel.HasOrthogonalStates)
    {
      EmitOrthogonalWouldDefer(writer, machineModel, state);
    }
    else
    {
      EmitWouldDefer(writer, machineModel, machineModel.TransitionsEquatableArray.ToArray(), machineModel.TriggersEquatableArray.ToArray(), state, machineHierarchy);
    }

    writer.Line("// Every deferred signal goes back to the front of the pool, oldest first; one still deferred returns.");
    writer.Line("private void ReleaseDeferred()");
    writer.Open();
    writer.Line($"for (global::System.Collections.Generic.LinkedListNode<{SignalType}>? node = DeferredPool.Last; node is not null; node = node.Previous)");
    writer.Open();
    writer.Line("EventPool.AddFirst(new PooledSignal(node.Value, false));");
    writer.Close();
    writer.Blank();
    writer.Line("ReleasedCount += DeferredPool.Count;");
    writer.Line("DeferredPool.Clear();");
    writer.Close();
    writer.Blank();

    writer.Line("// Every accepted request not yet taken, oldest first: the deferred queue, then the released signals");
    writer.Line("// still waiting at the front of the pool (review M1). Fresh signals behind them are not included.");
    writer.Line($"private {SignalType}[] DeferredSnapshot()");
    writer.Open();
    writer.Line($"{SignalType}[] deferred = new {SignalType}[DeferredPool.Count + ReleasedCount];");
    writer.Line("DeferredPool.CopyTo(deferred, 0);");
    writer.Line("global::System.Collections.Generic.LinkedListNode<PooledSignal>? node = EventPool.First;");
    writer.Line("for (int index = DeferredPool.Count; index < deferred.Length; index++)");
    writer.Open();
    writer.Line("deferred[index] = node!.Value.Signal;");
    writer.Line("node = node.Next;");
    writer.Close();
    writer.Blank();
    writer.Line("return deferred;");
    writer.Close();
    writer.Blank();
  }

  private static void EmitWouldDefer(Writer writer, MachineModel machineModel, TransitionModel[] transitions, TriggerModel[] triggers, string state, MachineHierarchy? machineHierarchy)
  {
    TransitionModel[] signalRows = transitions.Where(static transitionModel => transitionModel.IsSignalRow).ToArray();
    writer.Line($"private bool WouldDefer({SignalType} signal, out {state} deferring)");
    writer.Open();
    if (machineHierarchy is null)
    {
      writer.Line($"{state} source = State;");
    }
    else
    {
      writer.Line($"for ({state}? level = State; level is {state} source; level = ParentOf(source))");
      writer.Open();
    }

    if (signalRows.Length > 0)
    {
      writer.Line("for (int signalId = SignalIdOf(signal); signalId >= 0; signalId = NextSignalIdOf(signal, signalId))");
      writer.Open();
      writer.Line("switch (source, signalId)");
      writer.Open();
      foreach (IGrouping<(string Source, int TriggerId), TransitionModel> groupGrouping in Groups(signalRows))
      {
        TriggerModel triggerModel = triggers[groupGrouping.Key.TriggerId];
        TransitionModel[] rows = groupGrouping.ToArray();
        string typed = $"({triggerModel.SignalTypeName})signal";
        List<string> enabled = [];
        for (int i = 0; i < rows.Length; i++)
        {
          TransitionModel rowTransitionModel = rows[i];
          string guard = rowTransitionModel.GuardActivityModel is ActivityModel activityModel && !rowTransitionModel.IsElse
            ? $"{CallTarget(activityModel, MemberName(rows, i, triggerModel, "Guard"))}(MachineContext, {typed})"
            : "true";
          if (rowTransitionModel.TransitionTargetKind == TransitionTargetKind.Junction)
          {
            string select = $"Select{JunctionIdentifier(machineModel, rowTransitionModel.Target)}(signal, out _, out _)";
            enabled.Add(guard == "true" ? select : $"({guard} && {select})");
          }
          else
          {
            enabled.Add(guard);
          }
        }

        writer.Line($"case ({state}.{groupGrouping.Key.Source}, {triggerModel.ConstName}):");
        writer.Indent();
        writer.Line(enabled.Contains("true") ? "deferring = default;" : $"if ({string.Join(" || ", enabled)})");
        if (enabled.Contains("true"))
        {
          writer.Line("return false;");
        }
        else
        {
          writer.Open();
          writer.Line("deferring = default;");
          writer.Line("return false;");
          writer.Close();
          writer.Blank();
          writer.Line("break;");
        }

        writer.Outdent();
      }

      writer.Close();
      writer.Close();
      writer.Blank();
    }

    if (HasExplicitRefusals(machineModel))
    {
      writer.Line("if (ExplicitRefusalOf(source, signal) is not null)");
      writer.Open();
      writer.Line("deferring = default;");
      writer.Line("return false;");
      writer.Close();
      writer.Blank();
    }

    writer.Line("if (Defers(source, signal))");
    writer.Open();
    writer.Line("deferring = source;");
    writer.Line("return true;");
    writer.Close();
    if (machineHierarchy is not null)
    {
      writer.Close();
    }

    writer.Blank();
    writer.Line("deferring = default;");
    writer.Line("return false;");
    writer.Close();
    writer.Blank();
  }
}
