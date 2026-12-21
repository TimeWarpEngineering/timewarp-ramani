#region Purpose
// Emits the Enter_X and Exit_X sequences of each state.
#endregion
#region Design
// Step (14.2.3.9.6, flat case where the least common ancestor is the top region):
//   Exit_<source>()  ->  effect(context, signal)  ->  Enter_<target>()
// Enter_X sets State first, then runs the entry behavior. External self-transitions exit and
// re-enter (14.2.3.8.1 kind = external). FinalStates get Enter_X only: no exit, no behaviors and no
// outgoing rows (14.5.2.5). A signal dispatched in a FinalState finds no row and is discarded.
//
// EmitEnter:
// With invariants, Enter_ does nothing once a violation is pending (the rest of the
// compound transition is not entered), and a state with invariants checks them before it becomes
// active and before its entry behavior. A simple state with completion transitions queues its
// completion event after the entry behavior (no doActivity yet, 14.2.3.8.3); a final state queues
// the completion event of its composite parent when that parent has completion transitions (14.2.3.6).
// The doActivity starts after the entry behavior (14.2.3.4.3).
// The submachine is entered after the submachine state's entry behavior (14.2.3.4.7);
// a submachine state completes when its submachine does, not on entry.
// A composite with a doActivity completes once its region is final and the activity is done.
//
// EmitExit:
// An ongoing doActivity is aborted before the exit behavior (14.2.3.4.6).
// The submachine's active states are exited first, innermost first (14.2.3.4.6); after
// an exit point they are already exited and this does nothing.
// After a violation on entry, leaf can be a composite whose region was never
// entered; deep history keeps its last complete configuration then.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  private static void EmitEnter(Writer writer, MachineModel machineModel, StateModel stateModel, string state)
  {
    writer.Line($"private void Enter_{stateModel.Name}()");
    writer.Open();
    if (machineModel.HasInvariants)
    {
      writer.Line("if (PendingViolation is not null)");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (stateModel.InvariantsEquatableArray.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{stateModel.Name}) is string violated)");
      writer.Open();
      writer.Line($"ViolatedState = {state}.{stateModel.Name};");
      writer.Line($"PendingViolation = new global::TimeWarp.Ramani.InvariantViolated(\"{stateModel.Name}\", violated);");
      writer.Line("IsViolationOnEntry = true;");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"State = {state}.{stateModel.Name};");
    if (machineModel.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (stateModel.EntryActivityModel is ActivityModel activityModel)
    {
      writer.Line($"{CallTarget(activityModel, $"{stateModel.Name}EntryBehavior")}(MachineContext);");
    }

    if (stateModel.DoActivityModel is not null)
    {
      writer.Line($"Start{stateModel.Name}Activity();");
    }

    if (stateModel.IsSubmachineState)
    {
      writer.Line($"EnterSubmachine_{stateModel.Name}();");
    }

    bool hasCompletion(string name) => machineModel.TransitionsEquatableArray.Any(transitionModel => transitionModel.IsCompletion && transitionModel.Source == name);
    if (!stateModel.IsFinal && !stateModel.IsComposite && !stateModel.IsSubmachineState && stateModel.DoActivityModel is null && hasCompletion(stateModel.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{stateModel.Name});");
    }

    if (stateModel.IsFinal && stateModel.Parent is string parent && hasCompletion(parent))
    {
      if (machineModel.StatesEquatableArray.First(otherStateModel => otherStateModel.Name == parent).DoActivityModel is not null)
      {
        writer.Line($"if ({parent}IsDoDone)");
        writer.Open();
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
        writer.Close();
      }
      else
      {
        writer.Line($"CompletionPool.Enqueue({state}.{parent});");
      }
    }

    writer.Close();
    writer.Blank();
  }

  private static void EmitExit(Writer writer, MachineModel machineModel, StateModel stateModel, string state, MachineHierarchy? machineHierarchy)
  {
    writer.Line(stateModel.HistoryModel is null ? $"private void Exit_{stateModel.Name}()" : $"private void Exit_{stateModel.Name}({state} leaf)");
    writer.Open();
    if (stateModel.DoActivityModel is not null)
    {
      writer.Line($"Abort{stateModel.Name}Activity();");
    }

    if (stateModel.IsSubmachineState)
    {
      writer.Line($"{stateModel.Name}Submachine.ExitAsSubmachine();");
      writer.Line($"{stateModel.Name}SubmachineResult = default;");
    }

    if (stateModel.ExitActivityModel is ActivityModel exitActivityModel)
    {
      writer.Line($"{CallTarget(exitActivityModel, $"{stateModel.Name}ExitBehavior")}(MachineContext);");
    }

    if (stateModel.HistoryModel is HistoryModel historyModel && machineHierarchy is not null)
    {
      if (historyModel.IsDeep && machineModel.HasInvariants)
      {
        writer.Line("if (!IsComposite(leaf))");
        writer.Open();
        writer.Line($"{stateModel.Name}History = leaf;");
        writer.Close();
      }
      else if (historyModel.IsDeep)
      {
        writer.Line($"{stateModel.Name}History = leaf;");
      }
      else
      {
        writer.Line($"{stateModel.Name}History = leaf switch");
        writer.Open();
        foreach (StateModel childStateModel in machineHierarchy.ChildrenOf(stateModel.Name))
        {
          IEnumerable<string> below = machineHierarchy.States
            .Where(otherStateModel => otherStateModel.Name == childStateModel.Name || machineHierarchy.IsInside(otherStateModel.Name, childStateModel.Name))
            .Select(otherStateModel => $"{state}.{otherStateModel.Name}");
          writer.Line($"{string.Join(" or ", below)} => {state}.{childStateModel.Name},");
        }

        writer.Line($"_ => {stateModel.Name}History,");
        writer.Close(";");
      }
    }

    if (stateModel.Parent is string parent)
    {
      writer.Line($"State = {state}.{parent};");
    }

    writer.Close();
    writer.Blank();
  }
}
