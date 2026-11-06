#region Purpose
// Emits the Enter_X and Exit_X sequences of each state.
#endregion
#region Design
// Step (14.2.3.9.6, flat case where the least common ancestor is the top region):
//   Exit_<source>()  ->  effect(context, signal)  ->  Enter_<target>()
// Enter_X sets State first, then runs the entry behavior. External self-transitions exit and
// re-enter (14.2.3.8.1 kind = external). FinalStates get Enter_X only: no exit, no behaviors and no
// outgoing rows (14.5.2.5). A signal dispatched in a FinalState finds no row and is discarded.
#endregion

namespace TimeWarp.Ramani.Generators;

internal static partial class MachineEmitter
{
  // 060-007: with invariants, Enter_ does nothing once a violation is pending (the rest of the
  // compound transition is not entered), and a state with invariants checks them before it becomes
  // active and before its entry behavior. A simple state with completion transitions queues its
  // completion event after the entry behavior (no doActivity yet, 14.2.3.8.3); a final state queues
  // the completion event of its composite parent when that parent has completion transitions (14.2.3.6).
  private static void EmitEnter(Writer writer, MachineModel model, StateModel s, string state)
  {
    writer.Line($"private void Enter_{s.Name}()");
    writer.Open();
    if (model.HasInvariants)
    {
      writer.Line("if (PendingViolation is not null)");
      writer.Open();
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    if (s.Invariants.Length > 0)
    {
      writer.Line($"if (FirstViolatedInvariantOf({state}.{s.Name}) is string violated)");
      writer.Open();
      writer.Line($"ViolatedState = {state}.{s.Name};");
      writer.Line($"PendingViolation = new global::TimeWarp.Ramani.InvariantViolated(\"{s.Name}\", violated);");
      writer.Line("IsViolationOnEntry = true;");
      writer.Line("return;");
      writer.Close();
      writer.Blank();
    }

    writer.Line($"State = {state}.{s.Name};");
    if (model.HasInvariants)
    {
      writer.Line("HasEnteredState = true;");
    }

    if (s.Entry is ActivityModel entry)
    {
      writer.Line($"{CallTarget(entry, $"{s.Name}EntryBehavior")}(MachineContext);");
    }

    if (s.DoActivity is not null)
    {
      // 060-008: the doActivity starts after the entry behavior (14.2.3.4.3).
      writer.Line($"Start{s.Name}Activity();");
    }

    if (s.IsSubmachineState)
    {
      // 060-009: the submachine is entered after the submachine state's entry behavior (14.2.3.4.7);
      // a submachine state completes when its submachine does, not on entry.
      writer.Line($"EnterSubmachine_{s.Name}();");
    }

    bool hasCompletion(string name) => model.Transitions.Any(transition => transition.IsCompletion && transition.Source == name);
    if (!s.IsFinal && !s.IsComposite && !s.IsSubmachineState && s.DoActivity is null && hasCompletion(s.Name))
    {
      writer.Line($"CompletionPool.Enqueue({state}.{s.Name});");
    }

    if (s.IsFinal && s.Parent is string parent && hasCompletion(parent))
    {
      if (model.States.First(other => other.Name == parent).DoActivity is not null)
      {
        // 060-008: a composite with a doActivity completes once its region is final and the activity is done.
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

  private static void EmitExit(Writer writer, MachineModel model, StateModel s, string state, MachineHierarchy? hierarchy)
  {
    writer.Line(s.History is null ? $"private void Exit_{s.Name}()" : $"private void Exit_{s.Name}({state} leaf)");
    writer.Open();
    if (s.DoActivity is not null)
    {
      // 060-008: an ongoing doActivity is aborted before the exit behavior (14.2.3.4.6).
      writer.Line($"Abort{s.Name}Activity();");
    }

    if (s.IsSubmachineState)
    {
      // 060-009: the submachine's active states are exited first, innermost first (14.2.3.4.6); after
      // an exit point they are already exited and this does nothing.
      writer.Line($"{s.Name}Submachine.ExitAsSubmachine();");
      writer.Line($"{s.Name}SubmachineResult = default;");
    }

    if (s.Exit is ActivityModel exit)
    {
      writer.Line($"{CallTarget(exit, $"{s.Name}ExitBehavior")}(MachineContext);");
    }

    if (s.History is HistoryModel history && hierarchy is not null)
    {
      if (history.IsDeep && model.HasInvariants)
      {
        // 060-007: after a violation on entry, leaf can be a composite whose region was never
        // entered; deep history keeps its last complete configuration then.
        writer.Line("if (!IsComposite(leaf))");
        writer.Open();
        writer.Line($"{s.Name}History = leaf;");
        writer.Close();
      }
      else if (history.IsDeep)
      {
        writer.Line($"{s.Name}History = leaf;");
      }
      else
      {
        writer.Line($"{s.Name}History = leaf switch");
        writer.Open();
        foreach (StateModel child in hierarchy.ChildrenOf(s.Name))
        {
          IEnumerable<string> below = hierarchy.States
            .Where(other => other.Name == child.Name || hierarchy.IsInside(other.Name, child.Name))
            .Select(other => $"{state}.{other.Name}");
          writer.Line($"{string.Join(" or ", below)} => {state}.{child.Name},");
        }

        writer.Line($"_ => {s.Name}History,");
        writer.Close(";");
      }
    }

    if (s.Parent is string parent)
    {
      writer.Line($"State = {state}.{parent};");
    }

    writer.Close();
    writer.Blank();
  }
}
