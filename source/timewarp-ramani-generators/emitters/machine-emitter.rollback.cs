#region Purpose
// Emit a checkpoint for one dispatch, including any completion transitions it runs.
#endregion
#region Design
// Save slots directly so rollback runs no entry or exit behaviors. An exited activity needs
// a fresh activation because its old token is cancelled. Never reuse its activation id, as
// stale results may still reach the mailbox. A child can have exited or changed its own
// history, so restore its saved configuration into a fresh instance on failure.
// A posted end consumes the activation even without an exit. Avoid relaunching an
// unhandled fault when the mailbox is about to stop. A waited drain keeps processing older
// sends and reports the first failure after their waiters have settled.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitStepCheckpoint(Writer writer, MachineModel machineModel, string state, bool isActivityEnd = false)
  {
    writer.Line("int keep = EventPool.Count;");
    if (!isActivityEnd && machineModel.HasDeferrals)
    {
      writer.Line("int deferredBefore = DeferredPool.Count;");
    }

    writer.Line(machineModel.HasOrthogonalStates
      ? $"{state}?[] before = ({state}?[])ActiveIn.Clone();"
      : $"{state} before = State;");
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      string name = stateModel.Name;
      if (stateModel.HistoryModel is not null)
      {
        writer.Line($"{state}? before{name}History = {name}History;");
      }

      if (stateModel.IsSubmachineState)
      {
        writer.Line($"{ConfigurationType}? before{name}Child = State == {state}.{name} ? {name}Submachine.MachineConfiguration : null;");
      }

      if (stateModel.DoActivityModel is not null)
      {
        writer.Line($"long before{name}Activation = {name}Activation;");
        if (stateModel.IsComposite)
        {
          writer.Line($"bool before{name}Done = {name}IsDoDone;");
        }
      }
    }

    writer.Line("try");
    writer.Open();
  }

  private static void EmitStepRollback(Writer writer, MachineModel machineModel, bool isActivityEnd)
  {
    writer.Close();
    writer.Line(!isActivityEnd && (machineModel.HasDeferrals || machineModel.HasDoActivities)
      ? "catch (global::System.Exception exception)"
      : "catch");
    writer.Open();
    writer.Line(machineModel.HasOrthogonalStates ? "before.CopyTo(ActiveIn, 0);" : "State = before;");
    if (!isActivityEnd && machineModel.HasDeferrals)
    {
      writer.Line("if (!isReleased && DeferredPool.Count > deferredBefore)");
      writer.Open();
      writer.Line("DeferredPool.RemoveLast();");
      writer.Close();
    }

    writer.Line("AbortStep(keep);");
    foreach (StateModel stateModel in machineModel.StatesEquatableArray)
    {
      string name = stateModel.Name;
      if (stateModel.HistoryModel is not null)
      {
        writer.Line($"{name}History = before{name}History;");
      }

      if (stateModel.IsSubmachineState)
      {
        writer.Line($"{name}Submachine = new();");
        writer.Line($"{name}SubmachineResult = default;");
        writer.Line($"if (before{name}Child is not null)");
        writer.Open();
        writer.Line($"{name}Submachine.RestoreAsSubmachine(before{name}Child, MachineContext);");
        writer.Close();
      }

      if (stateModel.DoActivityModel is not null)
      {
        if (stateModel.IsComposite)
        {
          writer.Line($"{name}IsDoDone = before{name}Done;");
        }

        string newActivation = isActivityEnd ? $" && {name}Activation != 0" : string.Empty;
        writer.Line($"if ({name}Activation != before{name}Activation{newActivation})");
        writer.Open();
        writer.Line($"Abort{name}Activity();");
        if (!isActivityEnd)
        {
          writer.Line($"if (before{name}Activation != 0)");
          writer.Open();
          writer.Line($"Start{name}Activity();");
          writer.Close();
        }

        writer.Close();
      }
    }

    if (!isActivityEnd && machineModel.HasDeferrals)
    {
      writer.Line("if (isReleased && !exception.Data.IsReadOnly)");
      writer.Open();
      writer.Line("exception.Data[\"ReleasedSignal\"] = signal;");
      writer.Close();
    }

    if (!isActivityEnd && machineModel.HasDoActivities)
    {
      writer.Line("pooled.Waiter?.TrySetException(exception);");
    }

    writer.Line("throw;");
    writer.Close();
  }

  private static void EmitActivityDrain(Writer writer, MachineModel machineModel)
  {
    writer.Line("// A waited drain reports its first failure after settling the remaining waiters.");
    writer.Line($"private {StepType}? DrainSignals(bool isWaited)");
    writer.Open();
    writer.Line("global::System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;");
    writer.Line($"{StepType}? step = null;");
    writer.Line("do");
    writer.Open();
    writer.Line("try");
    writer.Open();
    writer.Line("step = DispatchEventPool();");
    writer.Close();
    writer.Line("catch (global::System.Exception exception) when (isWaited)");
    writer.Open();
    writer.Line("failure ??= global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);");
    if (machineModel.HasDeferrals)
    {
      writer.Line("// A failed guard can park the same release again. Let retained sends run first.");
      writer.Line("IsReleasePending = false;");
    }

    writer.Close();
    writer.Close();
    writer.Line("while (EventPool.Count > 0);");
    if (machineModel.HasDeferrals)
    {
      writer.Line("if (failure is not null && DeferredPool.Count > 0) IsReleasePending = true;");
    }

    writer.Line("if (IsCompleted)");
    writer.Open();
    writer.Line("PumpMailbox.Complete();");
    writer.Close();
    writer.Blank();
    writer.Line("failure?.Throw();");
    writer.Line("return step;");
    writer.Close();
    writer.Blank();
  }
}
